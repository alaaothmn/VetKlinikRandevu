using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            AdSoyad = model.AdSoyad.Trim(),
            PhoneNumber = model.Telefon,
            EmailConfirmed = true
        };

        var sonuc = await _userManager.CreateAsync(user, model.Sifre);
        if (sonuc.Succeeded)
        {
            // Kayıt olan herkes hayvan sahibi (Uye) olur
            await _userManager.AddToRoleAsync(user, Roller.Uye);
            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        foreach (var hata in sonuc.Errors)
            ModelState.AddModelError(string.Empty, TurkceHata(hata));

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await _signInManager.PasswordSignInAsync(
            model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);

        if (sonuc.Succeeded)
        {
            // Yalnızca site içi adreslere yönlendir (open redirect koruması)
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            // Admin doğrudan yönetim paneline gider
            var kullanici = await _userManager.FindByEmailAsync(model.Email);
            if (kullanici != null && await _userManager.IsInRoleAsync(kullanici, Roller.Admin))
                return RedirectToAction("Index", "Admin");

            return RedirectToAction("Index", "Home");
        }

        if (sonuc.IsLockedOut)
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yapıldı. Lütfen birkaç dakika sonra tekrar deneyin.");
        else
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private static string TurkceHata(IdentityError hata) => hata.Code switch
    {
        "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresiyle zaten bir hesap var.",
        "InvalidEmail" or "InvalidUserName" => "Geçersiz e-posta adresi.",
        "PasswordTooShort" => "Şifre çok kısa.",
        _ => "Kayıt sırasında bir hata oluştu. Bilgilerinizi kontrol edip tekrar deneyin."
    };
}
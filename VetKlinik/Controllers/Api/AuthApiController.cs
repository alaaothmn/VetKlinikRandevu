using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _kullanicilar;
    private readonly SignInManager<ApplicationUser> _girisYoneticisi;

    public AuthApiController(UserManager<ApplicationUser> kullanicilar,
                             SignInManager<ApplicationUser> girisYoneticisi)
    {
        _kullanicilar = kullanicilar;
        _girisYoneticisi = girisYoneticisi;
    }

    // E-posta + şifre ile giriş; başarılıysa Bearer token döner
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] ApiGirisDto dto)
    {
        var kullanici = await _kullanicilar.FindByEmailAsync(dto.Eposta);

        // Kullanıcı yok ve şifre yanlış aynı mesajı verir (hesap bilgisi sızdırılmaz)
        if (kullanici == null)
            return Unauthorized(HataBilgisi("E-posta veya şifre hatalı."));

        var sonuc = await _girisYoneticisi.CheckPasswordSignInAsync(kullanici, dto.Sifre, lockoutOnFailure: true);
        if (sonuc.IsLockedOut)
            return Unauthorized(HataBilgisi("Çok fazla hatalı deneme yapıldı. Bir süre sonra tekrar deneyin."));
        if (!sonuc.Succeeded)
            return Unauthorized(HataBilgisi("E-posta veya şifre hatalı."));

        var kimlik = await _girisYoneticisi.CreateUserPrincipalAsync(kullanici);
        return SignIn(kimlik, IdentityConstants.BearerScheme);
    }

    // Token'ın kime ait olduğunu gösterir (test ve README için)
    [Authorize(AuthenticationSchemes = ApiSemalari.Bearer)]
    [HttpGet("ben")]
    public async Task<IActionResult> Ben()
    {
        var kullanici = await _kullanicilar.GetUserAsync(User);
        if (kullanici == null) return Unauthorized();

        var roller = await _kullanicilar.GetRolesAsync(kullanici);
        return Ok(new { kullanici.Id, kullanici.Email, kullanici.AdSoyad, Roller = roller });
    }

    private static ProblemDetails HataBilgisi(string mesaj) => new()
    {
        Status = StatusCodes.Status401Unauthorized,
        Title = "Giriş başarısız",
        Detail = mesaj
    };
}
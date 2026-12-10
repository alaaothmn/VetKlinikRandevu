using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var uyeler = await _userManager.GetUsersInRoleAsync(Roller.Uye);

        var model = new AdminDashboardViewModel
        {
            HizmetSayisi = await _context.Hizmetler.CountAsync(),
            VeterinerSayisi = await _context.Veterinerler.CountAsync(),
            UyeSayisi = uyeler.Count,
            HayvanSayisi = await _context.EvcilHayvanlar.CountAsync(),
            BekleyenRandevuSayisi = await _context.Randevular
                .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor)
        };

        return View(model);
    }
}
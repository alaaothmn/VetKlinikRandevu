using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly ApplicationDbContext _context;

    public KlinikController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Tek klinik olduğu için liste ekranı yok, doğrudan düzenlemeye gider
    public IActionResult Index() => RedirectToAction(nameof(Edit));

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var klinik = await _context.Klinikler.AsNoTracking().OrderBy(k => k.Id).FirstOrDefaultAsync();

        if (klinik == null)
            return View(new KlinikFormViewModel());

        return View(new KlinikFormViewModel
        {
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(KlinikFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var klinik = await _context.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();
        if (klinik == null)
        {
            klinik = new Klinik();
            _context.Klinikler.Add(klinik);
        }

        klinik.Ad = model.Ad.Trim();
        klinik.Adres = model.Adres.Trim();
        klinik.Telefon = model.Telefon.Trim();
        klinik.AcilisSaati = model.AcilisSaati;
        klinik.KapanisSaati = model.KapanisSaati;
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Klinik bilgileri güncellendi.";

        // Yeni saatlerin dışında kalan kayıtlar silinmez, yalnızca uyarılır
        var acilis = klinik.AcilisSaati;
        var kapanis = klinik.KapanisSaati;

        var araliklar = await _context.Musaitlikler.AsNoTracking()
            .Select(m => new { m.BaslangicSaati, m.BitisSaati })
            .ToListAsync();
        var disindakiAralik = araliklar.Count(m => m.BaslangicSaati < acilis || m.BitisSaati > kapanis);

        var gelecekRandevular = await _context.Randevular.AsNoTracking()
            .Where(r => (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                        && r.BaslangicZamani > DateTime.Now)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();
        var disindakiRandevu = gelecekRandevular.Count(r =>
            TimeOnly.FromDateTime(r.BaslangicZamani) < acilis || TimeOnly.FromDateTime(r.BitisZamani) > kapanis);

        var uyarilar = new List<string>();
        if (disindakiAralik > 0)
            uyarilar.Add($"{disindakiAralik} hekim müsaitlik aralığı yeni klinik saatlerinin dışına taşıyor. " +
                         "Taşan kısımlar için randevu verilmez; gerekirse aralıkları güncelleyin.");
        if (disindakiRandevu > 0)
            uyarilar.Add($"{disindakiRandevu} gelecek randevu yeni klinik saatlerinin dışında kalıyor. " +
                         "Bu randevular iptal edilmedi, kontrol etmeniz gerekebilir.");

        if (uyarilar.Count > 0)
            TempData["Uyari"] = string.Join(" ", uyarilar);

        return RedirectToAction(nameof(Edit));
    }
}
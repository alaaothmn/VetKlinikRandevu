using System.Globalization;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private static readonly Expression<Func<Hizmet, HizmetListeSatiri>> SatirProjeksiyonu = h => new HizmetListeSatiri
    {
        Id = h.Id,
        Ad = h.Ad,
        Aciklama = h.Aciklama,
        SureDakika = h.SureDakika,
        Ucret = h.Ucret,
        Aktif = h.Aktif,
        RandevuSayisi = h.Randevular.Count,
        VeterinerSayisi = h.Veterinerler.Count
    };

    private readonly ApplicationDbContext _context;

    public HizmetlerController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Aynı adlı başka bir hizmet var mı? (Türkçe büyük/küçük harf duyarsız)
    private async Task<bool> AdKullanimdaMiAsync(string ad, int? haricId)
    {
        var adlar = await _context.Hizmetler.AsNoTracking()
            .Where(h => haricId == null || h.Id != haricId)
            .Select(h => h.Ad)
            .ToListAsync();

        return adlar.Any(m => string.Compare(m.Trim(), ad.Trim(), Tr, CompareOptions.IgnoreCase) == 0);
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _context.Hizmetler.AsNoTracking()
            .Select(SatirProjeksiyonu)
            .ToListAsync();

        liste = liste.OrderBy(h => h.Ad, StringComparer.Create(Tr, true)).ToList();
        return View(liste);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new HizmetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HizmetFormViewModel model)
    {
        if (await AdKullanimdaMiAsync(model.Ad ?? string.Empty, null))
            ModelState.AddModelError(nameof(model.Ad), "Bu adla bir hizmet zaten var.");

        if (!ModelState.IsValid)
            return View(model);

        _context.Hizmetler.Add(new Hizmet
        {
            Ad = model.Ad.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim(),
            SureDakika = model.SureDakika,
            Ucret = model.Ucret,
            Aktif = model.Aktif
        });
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{model.Ad.Trim()}' hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _context.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null)
            return NotFound();

        return View(new HizmetFormViewModel
        {
            Id = hizmet.Id,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Aktif = hizmet.Aktif
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HizmetFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (await AdKullanimdaMiAsync(model.Ad ?? string.Empty, id))
            ModelState.AddModelError(nameof(model.Ad), "Bu adla bir hizmet zaten var.");

        if (!ModelState.IsValid)
            return View(model);

        var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null)
            return NotFound();

        hizmet.Ad = model.Ad.Trim();
        hizmet.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
        hizmet.SureDakika = model.SureDakika;
        hizmet.Ucret = model.Ucret;
        hizmet.Aktif = model.Aktif;
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var satir = await _context.Hizmetler.AsNoTracking()
            .Where(h => h.Id == id)
            .Select(SatirProjeksiyonu)
            .FirstOrDefaultAsync();

        if (satir == null)
            return NotFound();

        return View(satir);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _context.Hizmetler
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet == null)
            return NotFound();

        if (await _context.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"'{hizmet.Ad}' hizmetinin randevuları olduğu için silinemez. " +
                               "Bunun yerine hizmeti düzenleyip 'Aktif' kutusunun işaretini kaldırabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Hizmetler.Remove(hizmet);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = $"'{hizmet.Ad}' hizmeti silinemedi. Lütfen tekrar deneyin.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }
}
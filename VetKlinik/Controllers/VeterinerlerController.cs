using System.Globalization;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private static readonly Expression<Func<Veteriner, VeterinerListeSatiri>> SatirProjeksiyonu = v => new VeterinerListeSatiri
    {
        Id = v.Id,
        AdSoyad = v.ApplicationUser.AdSoyad,
        Eposta = v.ApplicationUser.Email,
        Telefon = v.ApplicationUser.PhoneNumber,
        Aktif = v.Aktif,
        UzmanlikAlanlari = v.UzmanlikAlanlari.Select(u => u.Ad).ToList(),
        HizmetSayisi = v.Hizmetler.Count,
        MusaitlikSayisi = v.Musaitlikler.Count,
        RandevuSayisi = v.Randevular.Count
    };

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerlerController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private async Task<List<SecimOgesi>> HizmetSecenekleriAsync(HashSet<int> secili)
    {
        var hizmetler = await _context.Hizmetler.AsNoTracking()
            .Select(h => new { h.Id, h.Ad, h.Aktif })
            .ToListAsync();

        return hizmetler
            .OrderBy(h => h.Ad, StringComparer.Create(Tr, true))
            .Select(h => new SecimOgesi
            {
                Id = h.Id,
                Ad = h.Aktif ? h.Ad : h.Ad + " (pasif)",
                Secili = secili.Contains(h.Id)
            })
            .ToList();
    }

    private async Task<List<SecimOgesi>> UzmanlikSecenekleriAsync(HashSet<int> secili)
    {
        var alanlar = await _context.UzmanlikAlanlari.AsNoTracking()
            .Select(u => new { u.Id, u.Ad })
            .ToListAsync();

        return alanlar
            .OrderBy(u => u.Ad, StringComparer.Create(Tr, true))
            .Select(u => new SecimOgesi { Id = u.Id, Ad = u.Ad, Secili = secili.Contains(u.Id) })
            .ToList();
    }

    private static string TurkceHata(IdentityError hata) => hata.Code switch
    {
        "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresiyle zaten bir hesap var.",
        "InvalidEmail" or "InvalidUserName" => "Geçersiz e-posta adresi.",
        "PasswordTooShort" => "Şifre çok kısa.",
        _ => "Hesap oluşturulurken bir hata oluştu. Bilgileri kontrol edip tekrar deneyin."
    };

    public async Task<IActionResult> Index()
    {
        var liste = await _context.Veterinerler.AsNoTracking()
            .Select(SatirProjeksiyonu)
            .ToListAsync();

        liste = liste.OrderBy(v => v.AdSoyad, StringComparer.Create(Tr, true)).ToList();
        return View(liste);
    }

    // ---------------------------------------------------------------
    // Ekle
    // ---------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new VeterinerOlusturViewModel
        {
            Hizmetler = await HizmetSecenekleriAsync(new HashSet<int>()),
            UzmanlikAlanlari = await UzmanlikSecenekleriAsync(new HashSet<int>())
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerOlusturViewModel model)
    {
        var hizmetIdleri = model.Hizmetler.Where(h => h.Secili).Select(h => h.Id).ToHashSet();
        var uzmanlikIdleri = model.UzmanlikAlanlari.Where(u => u.Secili).Select(u => u.Id).ToHashSet();

        if (hizmetIdleri.Count == 0)
            ModelState.AddModelError(nameof(model.Hizmetler), "En az bir hizmet seçilmelidir.");

        if (!ModelState.IsValid)
            return View(model);

        // Gönderilen numaralar gerçekten var mı? (form kurcalamaya karşı)
        var hizmetler = await _context.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync();
        var alanlar = await _context.UzmanlikAlanlari.Where(u => uzmanlikIdleri.Contains(u.Id)).ToListAsync();
        if (hizmetler.Count != hizmetIdleri.Count || alanlar.Count != uzmanlikIdleri.Count)
            return BadRequest();

        var eposta = model.Eposta.Trim();

        // Hesap, rol ve profil ya birlikte oluşur ya hiç oluşmaz
        await using var islem = await _context.Database.BeginTransactionAsync();

        var kullanici = new ApplicationUser
        {
            UserName = eposta,
            Email = eposta,
            EmailConfirmed = true,
            AdSoyad = model.AdSoyad.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim()
        };

        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, TurkceHata(hata));
            return View(model);
        }

        var rolSonucu = await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);
        if (!rolSonucu.Succeeded)
        {
            await islem.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Veteriner rolü atanamadı. Lütfen tekrar deneyin.");
            return View(model);
        }

        _context.Veterinerler.Add(new Veteriner
        {
            ApplicationUserId = kullanici.Id,
            Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim(),
            Aktif = model.Aktif,
            Hizmetler = hizmetler,
            UzmanlikAlanlari = alanlar
        });
        await _context.SaveChangesAsync();
        await islem.CommitAsync();

        TempData["Basari"] = $"{kullanici.AdSoyad} hekim olarak eklendi. " +
                             "Randevu alınabilmesi için müsaitlik saatlerinin tanımlanması gerekir.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------------------------------------------------------
    // Düzenle
    // ---------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _context.Veterinerler.AsNoTracking()
            .Include(v => v.ApplicationUser)
            .Include(v => v.Hizmetler)
            .Include(v => v.UzmanlikAlanlari)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.ApplicationUser.AdSoyad,
            Telefon = veteriner.ApplicationUser.PhoneNumber,
            Aciklama = veteriner.Aciklama,
            Aktif = veteriner.Aktif,
            EpostaGoster = veteriner.ApplicationUser.Email,
            Hizmetler = await HizmetSecenekleriAsync(veteriner.Hizmetler.Select(h => h.Id).ToHashSet()),
            UzmanlikAlanlari = await UzmanlikSecenekleriAsync(veteriner.UzmanlikAlanlari.Select(u => u.Id).ToHashSet())
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var veteriner = await _context.Veterinerler
            .Include(v => v.ApplicationUser)
            .Include(v => v.Hizmetler)
            .Include(v => v.UzmanlikAlanlari)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound();

        var hizmetIdleri = model.Hizmetler.Where(h => h.Secili).Select(h => h.Id).ToHashSet();
        var uzmanlikIdleri = model.UzmanlikAlanlari.Where(u => u.Secili).Select(u => u.Id).ToHashSet();

        if (hizmetIdleri.Count == 0)
            ModelState.AddModelError(nameof(model.Hizmetler), "En az bir hizmet seçilmelidir.");

        if (!ModelState.IsValid)
        {
            model.EpostaGoster = veteriner.ApplicationUser.Email;
            return View(model);
        }

        var hizmetler = await _context.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync();
        var alanlar = await _context.UzmanlikAlanlari.Where(u => uzmanlikIdleri.Contains(u.Id)).ToListAsync();
        if (hizmetler.Count != hizmetIdleri.Count || alanlar.Count != uzmanlikIdleri.Count)
            return BadRequest();

        var pasifeAlindi = veteriner.Aktif && !model.Aktif;

        // Hesap bilgileri
        var kullanici = veteriner.ApplicationUser;
        kullanici.AdSoyad = model.AdSoyad.Trim();
        kullanici.PhoneNumber = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();
        var kullaniciSonucu = await _userManager.UpdateAsync(kullanici);
        if (!kullaniciSonucu.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Hesap bilgileri güncellenemedi. Lütfen tekrar deneyin.");
            model.EpostaGoster = kullanici.Email;
            return View(model);
        }

        // Profil bilgileri
        veteriner.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
        veteriner.Aktif = model.Aktif;

        // Seçimleri farka göre güncelle (silinenleri çıkar, yenileri ekle)
        foreach (var h in veteriner.Hizmetler.Where(h => !hizmetIdleri.Contains(h.Id)).ToList())
            veteriner.Hizmetler.Remove(h);
        foreach (var h in hizmetler.Where(h => veteriner.Hizmetler.All(x => x.Id != h.Id)))
            veteriner.Hizmetler.Add(h);

        foreach (var u in veteriner.UzmanlikAlanlari.Where(u => !uzmanlikIdleri.Contains(u.Id)).ToList())
            veteriner.UzmanlikAlanlari.Remove(u);
        foreach (var u in alanlar.Where(u => veteriner.UzmanlikAlanlari.All(x => x.Id != u.Id)))
            veteriner.UzmanlikAlanlari.Add(u);

        await _context.SaveChangesAsync();

        var mesaj = $"{kullanici.AdSoyad} güncellendi.";
        if (pasifeAlindi)
        {
            var gelecekRandevu = await _context.Randevular.CountAsync(r =>
                r.VeterinerId == id
                && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                && r.BaslangicZamani > DateTime.Now);

            if (gelecekRandevu > 0)
                mesaj += $" Bu hekimin {gelecekRandevu} gelecek randevusu var; bunlar etkilenmez, yeni randevu alınamaz.";
        }

        TempData["Basari"] = mesaj;
        return RedirectToAction(nameof(Index));
    }

    // ---------------------------------------------------------------
    // Sil
    // ---------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var satir = await _context.Veterinerler.AsNoTracking()
            .Where(v => v.Id == id)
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
        var veteriner = await _context.Veterinerler
            .Include(v => v.ApplicationUser)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
            return NotFound();

        var ad = veteriner.ApplicationUser.AdSoyad;

        if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = $"{ad} hekiminin randevuları olduğu için silinemez. " +
                               "Bunun yerine hekimi düzenleyip 'Aktif' kutusunun işaretini kaldırabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        var kullanici = veteriner.ApplicationUser;
        if (await _userManager.IsInRoleAsync(kullanici, Roller.Admin))
        {
            TempData["Hata"] = "Yönetici hesabına bağlı hekim profili buradan silinemez.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await using var islem = await _context.Database.BeginTransactionAsync();

            // Önce profil (müsaitlikler ve seçimler birlikte gider), sonra giriş hesabı
            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();

            var sonuc = await _userManager.DeleteAsync(kullanici);
            if (!sonuc.Succeeded)
            {
                await islem.RollbackAsync();
                TempData["Hata"] = $"{ad} silinemedi. Lütfen tekrar deneyin.";
                return RedirectToAction(nameof(Index));
            }

            await islem.CommitAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = $"{ad} silinemedi. Lütfen tekrar deneyin.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Basari"] = $"{ad} ve giriş hesabı silindi.";
        return RedirectToAction(nameof(Index));
    }
}

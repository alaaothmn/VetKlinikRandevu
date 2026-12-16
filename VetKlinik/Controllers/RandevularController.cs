using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize]
public class RandevularController : Controller
{
    private const string YonetimRolleri = Roller.Admin + "," + Roller.Veteriner;

    private readonly IRandevuService _randevular;
    private readonly ApplicationDbContext _db;

    public RandevularController(IRandevuService randevular, ApplicationDbContext db)
    {
        _randevular = randevular;
        _db = db;
    }

    // Tüm roller: liste, rolüne göre servis süzer
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var liste = await _randevular.ListeleAsync(KullaniciBaglami.Olustur(User), durum);
        ViewBag.Durum = durum;
        return View(liste);
    }

    // Tüm roller: yalnızca erişebildiği randevuyu görür, diğerleri 404
    public async Task<IActionResult> Details(int id)
    {
        var sonuc = await _randevular.GetirAsync(id, KullaniciBaglami.Olustur(User));
        if (!sonuc.Basarili)
        {
            if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
            TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }
        return View(sonuc.Veri);
    }

    // ---------- Randevu al (Üye) ----------

    [Authorize(Roles = Roller.Uye)]
    [HttpGet]
    public async Task<IActionResult> Al(int? hayvanId, int? hizmetId, string? tarih)
    {
        return View(await FormuHazirlaAsync(hayvanId, hizmetId, tarih));
    }

    [Authorize(Roles = Roller.Uye)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlFormu form)
    {
        var yonlendirme = RedirectToAction(nameof(Al),
            new { hayvanId = form.EvcilHayvanId, hizmetId = form.HizmetId, tarih = form.Tarih });

        if (!TarihCoz(form.Tarih, out var tarih) || !SaatCoz(form.Saat, out var saat))
        {
            TempData["Hata"] = "Tarih veya saat geçersiz.";
            return yonlendirme;
        }

        var dto = new RandevuOlusturDto
        {
            EvcilHayvanId = form.EvcilHayvanId,
            HizmetId = form.HizmetId,
            VeterinerId = form.VeterinerId,
            Baslangic = tarih.ToDateTime(saat)
        };

        var sonuc = await _randevular.OlusturAsync(dto, KullaniciBaglami.Olustur(User));
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Mesaj;
            return yonlendirme;     // güncel uygun saatler yeniden listelenir
        }

        TempData["Basari"] = "Randevu talebiniz alındı. Onaylandığında durumu 'Onaylandı' olacaktır.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- İptal ----------

    [HttpGet]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevular.GetirAsync(id, KullaniciBaglami.Olustur(User));
        if (!sonuc.Basarili)
        {
            if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
            TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }
        return View(sonuc.Veri);
    }

    [HttpPost, ActionName("Iptal"), ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalOnay(int id)
    {
        var sonuc = await _randevular.IptalEtAsync(id, KullaniciBaglami.Olustur(User));
        Bildir(sonuc, "Randevu iptal edildi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Onay / red (Admin, Veteriner) ----------

    [Authorize(Roles = YonetimRolleri)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var sonuc = await _randevular.OnaylaAsync(id, KullaniciBaglami.Olustur(User));
        Bildir(sonuc, "Randevu onaylandı.");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = YonetimRolleri)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        var sonuc = await _randevular.ReddetAsync(id, KullaniciBaglami.Olustur(User));
        Bildir(sonuc, "Randevu reddedildi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Tamamla + muayene notu (Admin, Veteriner) ----------

    [Authorize(Roles = YonetimRolleri)]
    [HttpGet]
    public async Task<IActionResult> Tamamla(int id)
    {
        var sonuc = await _randevular.GetirAsync(id, KullaniciBaglami.Olustur(User));
        if (!sonuc.Basarili)
        {
            if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
            TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        if (sonuc.Veri!.Durum != RandevuDurumu.Onaylandi)
        {
            TempData["Hata"] = "Yalnızca onaylanmış randevular tamamlanabilir.";
            return RedirectToAction(nameof(Index));
        }

        return View(new MuayeneNotuFormu { Id = id, Not = sonuc.Veri.MuayeneNotu, Randevu = sonuc.Veri });
    }

    [Authorize(Roles = YonetimRolleri)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(MuayeneNotuFormu form)
    {
        var kb = KullaniciBaglami.Olustur(User);

        if (!ModelState.IsValid)
            return await FormuYenidenGosterAsync(form, kb);

        var sonuc = await _randevular.TamamlaAsync(form.Id, form.Not, kb);
        if (sonuc.Basarili)
            TempData["Basari"] = "Randevu tamamlandı.";
        else if (sonuc.Tur == HataTuru.Bulunamadi)
            return NotFound();
        else
            TempData["Hata"] = sonuc.Mesaj;

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = YonetimRolleri)]
    [HttpGet]
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var sonuc = await _randevular.GetirAsync(id, KullaniciBaglami.Olustur(User));
        if (!sonuc.Basarili)
        {
            if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
            TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        if (sonuc.Veri!.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Muayene notu yalnızca tamamlanmış randevular için düzenlenir.";
            return RedirectToAction(nameof(Index));
        }

        return View(new MuayeneNotuFormu { Id = id, Not = sonuc.Veri.MuayeneNotu, Randevu = sonuc.Veri });
    }

    [Authorize(Roles = YonetimRolleri)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(MuayeneNotuFormu form)
    {
        var kb = KullaniciBaglami.Olustur(User);

        if (string.IsNullOrWhiteSpace(form.Not))
            ModelState.AddModelError(nameof(form.Not), "Muayene notu boş olamaz.");

        if (!ModelState.IsValid)
            return await FormuYenidenGosterAsync(form, kb);

        var sonuc = await _randevular.MuayeneNotuKaydetAsync(form.Id, form.Not!, kb);
        if (sonuc.Basarili)
            TempData["Basari"] = "Muayene notu kaydedildi.";
        else if (sonuc.Tur == HataTuru.Bulunamadi)
            return NotFound();
        else
            TempData["Hata"] = sonuc.Mesaj;

        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------

    private void Bildir<T>(IslemSonucu<T> sonuc, string basariMesaji)
    {
        if (sonuc.Basarili) TempData["Basari"] = basariMesaji;
        else TempData["Hata"] = sonuc.Mesaj;
    }

    // Doğrulama hatasında aynı ekranı, randevu bilgisiyle birlikte yeniden gösterir
    private async Task<IActionResult> FormuYenidenGosterAsync(MuayeneNotuFormu form, KullaniciBaglami kb)
    {
        var sonuc = await _randevular.GetirAsync(form.Id, kb);
        if (!sonuc.Basarili)
        {
            if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
            TempData["Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }
        form.Randevu = sonuc.Veri;
        return View(form);
    }

    private async Task<RandevuAlViewModel> FormuHazirlaAsync(int? hayvanId, int? hizmetId, string? tarih)
    {
        var kb = KullaniciBaglami.Olustur(User);

        var hayvanlar = await _db.Set<EvcilHayvan>().AsNoTracking()
            .Where(h => h.SahipId == kb.Id)
            .OrderBy(h => h.Ad).ToListAsync();

        var hizmetler = await _db.Set<Hizmet>().AsNoTracking()
            .Where(h => h.Aktif)
            .OrderBy(h => h.Ad).ToListAsync();

        // Başkasının hayvan numarası gelirse yok sayılır
        if (hayvanId.HasValue && !hayvanlar.Any(h => h.Id == hayvanId.Value)) hayvanId = null;

        var vm = new RandevuAlViewModel
        {
            EvcilHayvanId = hayvanId,
            HizmetId = hizmetId,
            Tarih = tarih,
            MinTarih = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            MaxTarih = DateTime.Today.AddDays(60).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Hayvanlar = hayvanlar
                .Select(h => new SelectListItem($"{h.Ad} ({h.Tur})", h.Id.ToString(), h.Id == hayvanId))
                .ToList(),
            Hizmetler = hizmetler
                .Select(h => new SelectListItem(
                    $"{h.Ad} ({h.SureDakika} dk, {h.Ucret:N2} ₺)", h.Id.ToString(), h.Id == hizmetId))
                .ToList()
        };

        // Arama yalnızca üç seçim de yapıldıysa çalışır
        if (hayvanId.HasValue && hizmetId.HasValue && !string.IsNullOrWhiteSpace(tarih))
        {
            if (!TarihCoz(tarih, out var gun))
            {
                vm.Hata = "Tarih geçersiz.";
                return vm;
            }

            var sonuc = await _randevular.UygunSaatleriGetirAsync(hizmetId.Value, gun);
            if (sonuc.Basarili) vm.Uygunlar = sonuc.Veri ?? new();
            else vm.Hata = sonuc.Mesaj;
        }

        return vm;
    }

    private static bool TarihCoz(string? metin, out DateOnly tarih) =>
        DateOnly.TryParseExact(metin, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out tarih);

    private static bool SaatCoz(string? metin, out TimeOnly saat) =>
        TimeOnly.TryParseExact(metin, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out saat);
}
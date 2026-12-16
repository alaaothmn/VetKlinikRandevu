using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
public class AsilarController : Controller
{
    private readonly IAsiService _asiService;

    public AsilarController(IAsiService asiService)
    {
        _asiService = asiService;
    }

    private KullaniciBaglami Baglam => KullaniciBaglami.Olustur(User);

    private static AsiKaydiYazDto YazDto(AsiFormViewModel m) => new()
    {
        EvcilHayvanId = m.EvcilHayvanId,
        AsiAdi = m.AsiAdi,
        YapildigiTarih = m.YapildigiTarih!.Value,
        SonrakiDozTarihi = m.SonrakiDozTarihi
    };

    private IActionResult YazmaYetkisiYok(int hayvanId)
    {
        TempData["Hata"] = "Bu hayvana aşı kaydı girme yetkiniz yok. " +
                           "Aşı kaydı girebilmek için hayvanla onaylanmış veya tamamlanmış bir randevunuz olmalıdır.";
        return RedirectToAction(nameof(Index), new { hayvanId });
    }

    private async Task HayvanAdiYukleAsync(AsiFormViewModel model)
    {
        var takvim = await _asiService.TakvimGetirAsync(model.EvcilHayvanId, Baglam);
        if (takvim.Basarili)
            model.EvcilHayvanAdi = takvim.Veri!.EvcilHayvanAdi;
    }

    // ---------------------------------------------------------------
    // Hayvanın aşı sayfası
    // ---------------------------------------------------------------
    public async Task<IActionResult> Index(int hayvanId)
    {
        var sonuc = await _asiService.TakvimGetirAsync(hayvanId, Baglam);
        if (!sonuc.Basarili)
            return NotFound();

        return View(new AsiSayfaViewModel
        {
            Takvim = sonuc.Veri!,
            YazabilirMi = await _asiService.YazmaYetkisiVarMiAsync(hayvanId, Baglam),
            YoneticiMi = User.IsInRole(Roller.Admin)
        });
    }

    // ---------------------------------------------------------------
    // Ekle
    // ---------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Create(int hayvanId)
    {
        if (!await _asiService.YazmaYetkisiVarMiAsync(hayvanId, Baglam))
            return YazmaYetkisiYok(hayvanId);

        var model = new AsiFormViewModel
        {
            EvcilHayvanId = hayvanId,
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
        };
        await HayvanAdiYukleAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AsiFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await HayvanAdiYukleAsync(model);
            return View(model);
        }

        var sonuc = await _asiService.EkleAsync(YazDto(model), Baglam);

        if (sonuc.Basarili)
        {
            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index), new { hayvanId = model.EvcilHayvanId });
        }

        if (sonuc.Tur == HataTuru.Gecersiz)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await HayvanAdiYukleAsync(model);
            return View(model);
        }

        TempData["Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index), new { hayvanId = model.EvcilHayvanId });
    }

    // ---------------------------------------------------------------
    // Düzenle
    // ---------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await _asiService.KayitGetirAsync(id, Baglam);
        if (!kayit.Basarili)
            return NotFound();

        var k = kayit.Veri!;
        if (!await _asiService.YazmaYetkisiVarMiAsync(k.EvcilHayvanId, Baglam))
            return YazmaYetkisiYok(k.EvcilHayvanId);

        return View(new AsiFormViewModel
        {
            Id = k.Id,
            EvcilHayvanId = k.EvcilHayvanId,
            EvcilHayvanAdi = k.EvcilHayvanAdi,
            AsiAdi = k.AsiAdi,
            YapildigiTarih = k.YapildigiTarih,
            SonrakiDozTarihi = k.SonrakiDozTarihi
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AsiFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        // Hayvan formdan değil, kayıttan alınır (form kurcalamaya karşı)
        var mevcut = await _asiService.KayitGetirAsync(id, Baglam);
        if (!mevcut.Basarili)
            return NotFound();

        model.EvcilHayvanId = mevcut.Veri!.EvcilHayvanId;
        model.EvcilHayvanAdi = mevcut.Veri.EvcilHayvanAdi;

        if (!ModelState.IsValid)
            return View(model);

        var sonuc = await _asiService.GuncelleAsync(id, YazDto(model), Baglam);

        if (sonuc.Basarili)
        {
            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index), new { hayvanId = model.EvcilHayvanId });
        }

        if (sonuc.Tur == HataTuru.Gecersiz)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            return View(model);
        }

        TempData["Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index), new { hayvanId = model.EvcilHayvanId });
    }

    // ---------------------------------------------------------------
    // Sil
    // ---------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await _asiService.KayitGetirAsync(id, Baglam);
        if (!kayit.Basarili)
            return NotFound();

        if (!await _asiService.YazmaYetkisiVarMiAsync(kayit.Veri!.EvcilHayvanId, Baglam))
            return YazmaYetkisiYok(kayit.Veri.EvcilHayvanId);

        return View(kayit.Veri);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kayit = await _asiService.KayitGetirAsync(id, Baglam);
        if (!kayit.Basarili)
            return NotFound();

        var hayvanId = kayit.Veri!.EvcilHayvanId;
        var sonuc = await _asiService.SilAsync(id, Baglam);

        if (sonuc.Basarili)
            TempData["Basari"] = $"{kayit.Veri.AsiAdi} kaydı silindi.";
        else
            TempData["Hata"] = sonuc.Mesaj;

        return RedirectToAction(nameof(Index), new { hayvanId });
    }
}

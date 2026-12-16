using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = $"{Roller.Admin},{Roller.Uye}")]
public class HayvanlarController : Controller
{
    private const long EnBuyukFotografBoyutu = 2 * 1024 * 1024;
    private const int IstekSiniri = 4 * 1024 * 1024;
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly CultureInfo Tr = new("tr-TR");

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAsiService _asiService;
    private readonly IWebHostEnvironment _env;

    public HayvanlarController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IAsiService asiService,
        IWebHostEnvironment env)
    {
        _context = context;
        _userManager = userManager;
        _asiService = asiService;
        _env = env;
    }

    private string? KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool AdminMi => User.IsInRole(Roller.Admin);

    // Kullanıcının erişebildiği hayvanlar: admin hepsini, üye yalnızca kendisininkini görür.
    // Tüm işlemler bu sorgudan geçtiği için başkasının kaydı "bulunamadı" (404) olur.
    private IQueryable<EvcilHayvan> GorunurHayvanlar()
    {
        var sorgu = _context.EvcilHayvanlar.AsQueryable();
        if (AdminMi)
            return sorgu;

        var kullaniciId = KullaniciId;
        return sorgu.Where(h => h.SahipId == kullaniciId);
    }

    private async Task SahipleriYukleAsync(HayvanFormViewModel model)
    {
        var uyeler = await _userManager.GetUsersInRoleAsync(Roller.Uye);
        model.Sahipler = uyeler
            .OrderBy(u => u.AdSoyad, StringComparer.Create(Tr, true))
            .Select(u => new SelectListItem($"{u.AdSoyad} ({u.Email})", u.Id))
            .ToList();
    }

    // ---------------------------------------------------------------
    // Fotoğraf işlemleri
    // ---------------------------------------------------------------
    private static async Task<string?> FotografDogrulaAsync(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0)
            return null;

        if (dosya.Length > EnBuyukFotografBoyutu)
            return "Fotoğraf en fazla 2 MB olabilir.";

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            return "Yalnızca JPG, PNG veya WEBP türünde fotoğraf yüklenebilir.";

        // Uzantıya güvenmeyiz: dosyanın ilk baytları gerçekten bir resim mi?
        var b = new byte[12];
        await using var akis = dosya.OpenReadStream();
        var okunan = await akis.ReadAtLeastAsync(b.AsMemory(), b.Length, throwOnEndOfStream: false);
        if (okunan < b.Length)
            return "Dosya geçerli bir fotoğraf değil.";

        var jpeg = b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
        var png = b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47
                  && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A;
        var webp = b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46
                   && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50;

        return jpeg || png || webp ? null : "Dosya geçerli bir fotoğraf değil.";
    }

    private async Task<string> FotografKaydetAsync(IFormFile dosya)
    {
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (uzanti == ".jpeg")
            uzanti = ".jpg";

        var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        // Kullanıcının verdiği ad kullanılmaz, rastgele ad üretilir
        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
        await using (var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.CreateNew))
        {
            await dosya.CopyToAsync(akis);
        }

        return $"uploads/hayvanlar/{dosyaAdi}";
    }

    private void FotografSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol))
            return;

        // Yalnızca dosya adı alınır, klasörden çıkılamaz
        var dosyaAdi = Path.GetFileName(yol);
        if (string.IsNullOrEmpty(dosyaAdi))
            return;

        var tamYol = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar", dosyaAdi);
        if (System.IO.File.Exists(tamYol))
            System.IO.File.Delete(tamYol);
    }

    // ---------------------------------------------------------------
    // Liste ve detay
    // ---------------------------------------------------------------
    public async Task<IActionResult> Index()
    {
        var liste = await GorunurHayvanlar().AsNoTracking()
            .Select(h => new HayvanListeSatiri
            {
                Id = h.Id,
                Ad = h.Ad,
                Tur = h.Tur,
                Irk = h.Irk,
                DogumTarihi = h.DogumTarihi,
                Kilo = h.Kilo,
                FotografYolu = h.FotografYolu,
                SahipAdSoyad = h.Sahip.AdSoyad,
                RandevuSayisi = h.Randevular.Count,
                AsiSayisi = h.AsiKayitlari.Count
            })
            .ToListAsync();

        liste = liste.OrderBy(h => h.Ad, StringComparer.Create(Tr, true)).ToList();
        return View(liste);
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await GorunurHayvanlar().AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new HayvanDetayViewModel
            {
                Id = h.Id,
                Ad = h.Ad,
                Tur = h.Tur,
                Irk = h.Irk,
                DogumTarihi = h.DogumTarihi,
                Kilo = h.Kilo,
                FotografYolu = h.FotografYolu,
                SahipAdSoyad = h.Sahip.AdSoyad,
                SahipEposta = h.Sahip.Email,
                RandevuSayisi = h.Randevular.Count,
                AsiSayisi = h.AsiKayitlari.Count
            })
            .FirstOrDefaultAsync();

        if (model == null)
            return NotFound();

        var takvim = await _asiService.TakvimGetirAsync(id, KullaniciBaglami.Olustur(User));
        if (takvim.Basarili)
            model.Takvim = takvim.Veri;
        else
            model.TakvimHatasi = takvim.Mesaj;

        return View(model);
    }

    // ---------------------------------------------------------------
    // Ekle
    // ---------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new HayvanFormViewModel { AdminMi = AdminMi };
        if (AdminMi)
            await SahipleriYukleAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(IstekSiniri)]
    public async Task<IActionResult> Create(HayvanFormViewModel model)
    {
        model.AdminMi = AdminMi;

        // Üye için sahip her zaman kendisidir (formdan gelen değer yok sayılır)
        string? sahipId;
        if (AdminMi)
        {
            var sahip = string.IsNullOrEmpty(model.SahipId) ? null : await _userManager.FindByIdAsync(model.SahipId);
            if (sahip == null || !await _userManager.IsInRoleAsync(sahip, Roller.Uye))
                ModelState.AddModelError(nameof(model.SahipId), "Hayvan sahibini seçiniz.");

            sahipId = sahip?.Id;
        }
        else
        {
            sahipId = KullaniciId;
        }

        var fotografHatasi = await FotografDogrulaAsync(model.Fotograf);
        if (fotografHatasi != null)
            ModelState.AddModelError(nameof(model.Fotograf), fotografHatasi);

        if (!ModelState.IsValid || sahipId == null)
        {
            if (AdminMi)
                await SahipleriYukleAsync(model);
            return View(model);
        }

        string? fotografYolu = null;
        if (model.Fotograf is { Length: > 0 })
            fotografYolu = await FotografKaydetAsync(model.Fotograf);

        _context.EvcilHayvanlar.Add(new EvcilHayvan
        {
            SahipId = sahipId,
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = model.Irk.Trim(),
            DogumTarihi = model.DogumTarihi!.Value,
            Kilo = model.Kilo!.Value,
            FotografYolu = fotografYolu
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            FotografSil(fotografYolu);
            ModelState.AddModelError(string.Empty, "Kayıt sırasında bir hata oluştu. Lütfen tekrar deneyin.");
            if (AdminMi)
                await SahipleriYukleAsync(model);
            return View(model);
        }

        TempData["Basari"] = $"{model.Ad.Trim()} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------------------------------------------------------
    // Düzenle
    // ---------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await GorunurHayvanlar().AsNoTracking()
            .Include(h => h.Sahip)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan == null)
            return NotFound();

        return View(new HayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotograf = hayvan.FotografYolu,
            SahipAdi = hayvan.Sahip.AdSoyad,
            AdminMi = AdminMi
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(IstekSiniri)]
    public async Task<IActionResult> Edit(int id, HayvanFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var hayvan = await GorunurHayvanlar()
            .Include(h => h.Sahip)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan == null)
            return NotFound();

        model.AdminMi = AdminMi;
        model.MevcutFotograf = hayvan.FotografYolu;
        model.SahipAdi = hayvan.Sahip.AdSoyad;

        var fotografHatasi = await FotografDogrulaAsync(model.Fotograf);
        if (fotografHatasi != null)
            ModelState.AddModelError(nameof(model.Fotograf), fotografHatasi);

        if (!ModelState.IsValid)
            return View(model);

        var eskiYol = hayvan.FotografYolu;
        string? yeniYol = null;

        if (model.Fotograf is { Length: > 0 })
        {
            yeniYol = await FotografKaydetAsync(model.Fotograf);
            hayvan.FotografYolu = yeniYol;
        }
        else if (model.FotografiKaldir)
        {
            hayvan.FotografYolu = null;
        }

        hayvan.Ad = model.Ad.Trim();
        hayvan.Tur = model.Tur.Trim();
        hayvan.Irk = model.Irk.Trim();
        hayvan.DogumTarihi = model.DogumTarihi!.Value;
        hayvan.Kilo = model.Kilo!.Value;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            FotografSil(yeniYol);
            ModelState.AddModelError(string.Empty, "Kayıt sırasında bir hata oluştu. Lütfen tekrar deneyin.");
            return View(model);
        }

        // Kayıt başarılı olduktan sonra eski dosya silinir
        if (!string.IsNullOrEmpty(eskiYol) && eskiYol != hayvan.FotografYolu)
            FotografSil(eskiYol);

        TempData["Basari"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------------------------------------------------------
    // Sil
    // ---------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var satir = await GorunurHayvanlar().AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new HayvanListeSatiri
            {
                Id = h.Id,
                Ad = h.Ad,
                Tur = h.Tur,
                Irk = h.Irk,
                DogumTarihi = h.DogumTarihi,
                Kilo = h.Kilo,
                FotografYolu = h.FotografYolu,
                SahipAdSoyad = h.Sahip.AdSoyad,
                RandevuSayisi = h.Randevular.Count,
                AsiSayisi = h.AsiKayitlari.Count
            })
            .FirstOrDefaultAsync();

        if (satir == null)
            return NotFound();

        return View(satir);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await GorunurHayvanlar()
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan == null)
            return NotFound();

        if (await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            TempData["Hata"] = $"{hayvan.Ad} için randevu geçmişi bulunduğu için kayıt silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var ad = hayvan.Ad;
        var fotografYolu = hayvan.FotografYolu;

        try
        {
            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = $"{ad} silinemedi. Lütfen tekrar deneyin.";
            return RedirectToAction(nameof(Index));
        }

        FotografSil(fotografYolu);

        TempData["Basari"] = $"{ad} silindi.";
        return RedirectToAction(nameof(Index));
    }
}
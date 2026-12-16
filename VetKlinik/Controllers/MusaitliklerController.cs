using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
public class MusaitliklerController : Controller
{
    private static readonly RandevuDurumu[] AktifDurumlar =
        { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    private readonly ApplicationDbContext _context;

    public MusaitliklerController(ApplicationDbContext context)
    {
        _context = context;
    }

    private static string Saat(TimeOnly saat) => saat.ToString("HH:mm");

    // Admin: istenen hekim. Veteriner: adrese ne yazılırsa yazılsın yalnızca kendisi.
    private async Task<Veteriner?> ErisilebilirVeterinerAsync(int? veterinerId)
    {
        var sorgu = _context.Veterinerler.Include(v => v.ApplicationUser).AsQueryable();

        if (User.IsInRole(Roller.Admin))
        {
            if (veterinerId == null)
                return null;

            return await sorgu.FirstOrDefaultAsync(v => v.Id == veterinerId);
        }

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await sorgu.FirstOrDefaultAsync(v => v.ApplicationUserId == kullaniciId);
    }

    private async Task<MusaitlikSayfaViewModel> SayfaOlusturAsync(Veteriner veteriner, MusaitlikEkleViewModel form)
    {
        var klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync();
        var araliklar = await _context.Musaitlikler.AsNoTracking()
            .Where(m => m.VeterinerId == veteriner.Id)
            .ToListAsync();

        return new MusaitlikSayfaViewModel
        {
            VeterinerId = veteriner.Id,
            VeterinerAdSoyad = veteriner.ApplicationUser.AdSoyad,
            YoneticiMi = User.IsInRole(Roller.Admin),
            KlinikSaatleri = klinik == null
                ? "tanımlanmamış"
                : $"{Saat(klinik.AcilisSaati)} - {Saat(klinik.KapanisSaati)}",
            Gunler = GunBilgisi.Sirali.Select(gun => new GunSatiri
            {
                Gun = gun,
                GunAdi = GunBilgisi.Adi(gun),
                Araliklar = araliklar
                    .Where(m => m.Gun == gun)
                    .OrderBy(m => m.BaslangicSaati)
                    .Select(m => new AralikSatiri
                    {
                        Id = m.Id,
                        Baslangic = Saat(m.BaslangicSaati),
                        Bitis = Saat(m.BitisSaati)
                    })
                    .ToList()
            }).ToList(),
            GunSecenekleri = GunBilgisi.Sirali
                .Select(gun => new SelectListItem(GunBilgisi.Adi(gun), ((int)gun).ToString()))
                .ToList(),
            Form = form
        };
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? veterinerId)
    {
        var veteriner = await ErisilebilirVeterinerAsync(veterinerId);

        if (veteriner == null)
        {
            // Admin hekim seçmeden geldiyse hekim listesine gönder
            if (User.IsInRole(Roller.Admin) && veterinerId == null)
                return RedirectToAction("Index", "Veterinerler");

            return NotFound();
        }

        return View(await SayfaOlusturAsync(veteriner, new MusaitlikEkleViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int veterinerId, [Bind(Prefix = "Form")] MusaitlikEkleViewModel form)
    {
        var veteriner = await ErisilebilirVeterinerAsync(veterinerId);
        if (veteriner == null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var baslangic = form.BaslangicSaati;
            var bitis = form.BitisSaati;
            var gun = (DayOfWeek)form.Gun;

            if (baslangic.Minute % 15 != 0 || bitis.Minute % 15 != 0)
            {
                ModelState.AddModelError("Form.BaslangicSaati",
                    "Saatler 15 dakikalık düzende olmalıdır (örn. 09:00, 09:15, 09:30).");
            }
            else if (bitis <= baslangic)
            {
                ModelState.AddModelError("Form.BitisSaati",
                    "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }
            else
            {
                var klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync();
                if (klinik != null && (baslangic < klinik.AcilisSaati || bitis > klinik.KapanisSaati))
                {
                    ModelState.AddModelError("Form.BaslangicSaati",
                        $"Aralık klinik çalışma saatleri ({Saat(klinik.AcilisSaati)} - {Saat(klinik.KapanisSaati)}) içinde olmalıdır.");
                }
                else
                {
                    // Aynı gündeki aralıklar belleğe alınıp karşılaştırılır
                    var gununAraliklari = await _context.Musaitlikler.AsNoTracking()
                        .Where(m => m.VeterinerId == veteriner.Id && m.Gun == gun)
                        .ToListAsync();

                    var cakisan = gununAraliklari.FirstOrDefault(m =>
                        m.BaslangicSaati < bitis && m.BitisSaati > baslangic);

                    if (cakisan != null)
                    {
                        ModelState.AddModelError("Form.BaslangicSaati",
                            $"Bu aralık, mevcut {GunBilgisi.Adi(gun)} aralığıyla " +
                            $"({Saat(cakisan.BaslangicSaati)} - {Saat(cakisan.BitisSaati)}) çakışıyor.");
                    }
                }
            }
        }

        if (!ModelState.IsValid)
            return View("Index", await SayfaOlusturAsync(veteriner, form));

        var yeniGun = (DayOfWeek)form.Gun;
        _context.Musaitlikler.Add(new Musaitlik
        {
            VeterinerId = veteriner.Id,
            Gun = yeniGun,
            BaslangicSaati = form.BaslangicSaati,
            BitisSaati = form.BitisSaati
        });
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{GunBilgisi.Adi(yeniGun)} {Saat(form.BaslangicSaati)} - {Saat(form.BitisSaati)} aralığı eklendi.";
        return RedirectToAction(nameof(Index), new { veterinerId = veteriner.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var aralik = await _context.Musaitlikler.FirstOrDefaultAsync(m => m.Id == id);
        if (aralik == null)
            return NotFound();

        var veteriner = await ErisilebilirVeterinerAsync(aralik.VeterinerId);

        // Veteriner başkasının aralığını silemez (varlığını da sızdırmayız)
        if (veteriner == null || veteriner.Id != aralik.VeterinerId)
            return NotFound();

        // Bu aralığa düşen gelecek randevular varsa silinemez
        var gelecekRandevular = await _context.Randevular.AsNoTracking()
            .Where(r => r.VeterinerId == veteriner.Id
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani > DateTime.Now)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var etkilenen = gelecekRandevular.Count(r =>
            r.BaslangicZamani.DayOfWeek == aralik.Gun
            && TimeOnly.FromDateTime(r.BaslangicZamani) >= aralik.BaslangicSaati
            && TimeOnly.FromDateTime(r.BitisZamani) <= aralik.BitisSaati);

        if (etkilenen > 0)
        {
            TempData["Hata"] = $"Bu aralıkta {etkilenen} gelecek randevu bulunduğu için silinemez. " +
                               "Önce bu randevuları iptal edin veya reddedin.";
            return RedirectToAction(nameof(Index), new { veterinerId = veteriner.Id });
        }

        _context.Musaitlikler.Remove(aralik);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{GunBilgisi.Adi(aralik.Gun)} {Saat(aralik.BaslangicSaati)} - {Saat(aralik.BitisSaati)} aralığı silindi.";
        return RedirectToAction(nameof(Index), new { veterinerId = veteriner.Id });
    }
}

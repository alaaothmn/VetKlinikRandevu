using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/raporlar")]
[Authorize(AuthenticationSchemes = ApiSemalari.Bearer + "," + ApiSemalari.Cookie, Roles = Roller.Admin)]
public class RaporlarApiController : ApiControllerBase
{
    private readonly ApplicationDbContext _db;

    public RaporlarApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /api/raporlar/hizmet-ozeti?baslangic=2026-12-01&bitis=2026-12-31
    // Ciro yalnızca "Tamamlandı" randevuların ücretlerinin toplamıdır.
    [HttpGet("hizmet-ozeti")]
    public async Task<IActionResult> HizmetOzeti([FromQuery] string? baslangic, [FromQuery] string? bitis)
    {
        var sorgu = _db.Set<Randevu>().AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(baslangic))
        {
            if (!DateOnly.TryParseExact(baslangic, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out var bas))
                return Hata(HataTuru.Gecersiz, "baslangic yyyy-MM-dd biçiminde olmalıdır.");
            var basZamani = bas.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= basZamani);
        }

        if (!string.IsNullOrWhiteSpace(bitis))
        {
            if (!DateOnly.TryParseExact(bitis, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out var bit))
                return Hata(HataTuru.Gecersiz, "bitis yyyy-MM-dd biçiminde olmalıdır.");
            var bitZamani = bit.AddDays(1).ToDateTime(TimeOnly.MinValue);   // bitiş günü dahil
            sorgu = sorgu.Where(r => r.BaslangicZamani < bitZamani);
        }

        // SQLite decimal toplamını veritabanında yapamaz, satırlar belleğe alınıp orada gruplanır
        var satirlar = await sorgu
            .Select(r => new { r.HizmetId, HizmetAdi = r.Hizmet.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        var ozet = satirlar
            .GroupBy(x => new { x.HizmetId, x.HizmetAdi })
            .Select(g => new HizmetOzetiDto
            {
                HizmetId = g.Key.HizmetId,
                HizmetAdi = g.Key.HizmetAdi,
                ToplamRandevu = g.Count(),
                TamamlananRandevu = g.Count(x => x.Durum == RandevuDurumu.Tamamlandi),
                Ciro = g.Where(x => x.Durum == RandevuDurumu.Tamamlandi).Sum(x => x.Ucret)
            })
            .OrderByDescending(x => x.Ciro)
            .ThenBy(x => x.HizmetAdi)
            .ToList();

        return Ok(new HizmetOzetiRaporuDto
        {
            ToplamCiro = ozet.Sum(x => x.Ciro),
            Hizmetler = ozet
        });
    }
}
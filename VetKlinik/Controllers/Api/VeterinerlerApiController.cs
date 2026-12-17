using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/veterinerler")]
public class VeterinerlerApiController : ApiControllerBase
{
    private readonly ApplicationDbContext _db;

    public VeterinerlerApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /api/veterinerler?uzmanlik=...&ad=...&hizmetId=...
    // Tüm filtreler isteğe bağlıdır ve birlikte kullanılabilir.
    [HttpGet]
    public async Task<IActionResult> Listele([FromQuery] string? uzmanlik,
                                             [FromQuery] string? ad,
                                             [FromQuery] int? hizmetId)
    {
        var sorgu = _db.Set<Veteriner>().AsNoTracking().Where(v => v.Aktif);

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var desen = $"%{uzmanlik.Trim()}%";
            sorgu = sorgu.Where(v => v.UzmanlikAlanlari.Any(u => EF.Functions.Like(u.Ad, desen)));
        }

        if (!string.IsNullOrWhiteSpace(ad))
        {
            var desen = $"%{ad.Trim()}%";
            sorgu = sorgu.Where(v => EF.Functions.Like(v.ApplicationUser.AdSoyad, desen));
        }

        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));

        var liste = await sorgu
            .OrderBy(v => v.ApplicationUser.AdSoyad)
            .Select(v => new VeterinerApiDto
            {
                Id = v.Id,
                AdSoyad = v.ApplicationUser.AdSoyad,
                Aciklama = v.Aciklama,
                UzmanlikAlanlari = v.UzmanlikAlanlari.Select(u => u.Ad).ToList(),
                Hizmetler = v.Hizmetler.Where(h => h.Aktif).Select(h => h.Ad).ToList()
            })
            .ToListAsync();

        return Ok(liste);
    }

    // GET /api/veterinerler/1
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Getir(int id)
    {
        var veteriner = await _db.Set<Veteriner>().AsNoTracking()
            .Where(v => v.Id == id && v.Aktif)
            .Select(v => new VeterinerApiDto
            {
                Id = v.Id,
                AdSoyad = v.ApplicationUser.AdSoyad,
                Aciklama = v.Aciklama,
                UzmanlikAlanlari = v.UzmanlikAlanlari.Select(u => u.Ad).ToList(),
                Hizmetler = v.Hizmetler.Where(h => h.Aktif).Select(h => h.Ad).ToList()
            })
            .FirstOrDefaultAsync();

        return veteriner == null
            ? Hata(HataTuru.Bulunamadi, "Veteriner bulunamadı.")
            : Ok(veteriner);
    }
}

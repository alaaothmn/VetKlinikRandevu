using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/uygun-saatler")]
public class UygunSaatlerApiController : ApiControllerBase
{
    private readonly IRandevuService _randevular;

    public UygunSaatlerApiController(IRandevuService randevular)
    {
        _randevular = randevular;
    }

    // GET /api/uygun-saatler?hizmetId=1&tarih=2026-12-18
    [HttpGet]
    public async Task<IActionResult> Getir([FromQuery] int? hizmetId, [FromQuery] string? tarih)
    {
        if (hizmetId is null)
            return Hata(HataTuru.Gecersiz, "hizmetId zorunludur.");

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out var gun))
            return Hata(HataTuru.Gecersiz, "tarih zorunludur ve yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-18).");

        return Sonuc(await _randevular.UygunSaatleriGetirAsync(hizmetId.Value, gun));
    }
}
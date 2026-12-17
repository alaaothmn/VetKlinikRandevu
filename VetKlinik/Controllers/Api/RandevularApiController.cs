using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/randevular")]
public class RandevularApiController : ApiControllerBase
{
    private readonly IRandevuService _randevular;

    public RandevularApiController(IRandevuService randevular)
    {
        _randevular = randevular;
    }

    // GET /api/randevular?durum=Bekliyor   (kullanıcı yalnızca kendi kapsamındakileri görür)
    [HttpGet]
    public async Task<IActionResult> Listele([FromQuery] RandevuDurumu? durum)
    {
        return Ok(await _randevular.ListeleAsync(Kullanici, durum));
    }

    // GET /api/randevular/5   (erişimi olmayan randevu için de 404 döner)
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Getir(int id)
    {
        return Sonuc(await _randevular.GetirAsync(id, Kullanici));
    }

    // POST /api/randevular   -> 201 Created
    [HttpPost]
    public async Task<IActionResult> Olustur([FromBody] RandevuOlusturDto talep)
    {
        var sonuc = await _randevular.OlusturAsync(talep, Kullanici);
        if (!sonuc.Basarili) return Hata(sonuc.Tur, sonuc.Mesaj);

        return CreatedAtAction(nameof(Getir), new { id = sonuc.Veri!.Id }, sonuc.Veri);
    }

    [HttpPost("{id:int}/onayla")]
    public async Task<IActionResult> Onayla(int id) =>
        Sonuc(await _randevular.OnaylaAsync(id, Kullanici));

    [HttpPost("{id:int}/reddet")]
    public async Task<IActionResult> Reddet(int id) =>
        Sonuc(await _randevular.ReddetAsync(id, Kullanici));

    [HttpPost("{id:int}/iptal")]
    public async Task<IActionResult> Iptal(int id) =>
        Sonuc(await _randevular.IptalEtAsync(id, Kullanici));

    // Gövde isteğe bağlı: { "muayeneNotu": "..." }
    [HttpPost("{id:int}/tamamla")]
    public async Task<IActionResult> Tamamla(int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] TamamlaApiDto? dto) =>
        Sonuc(await _randevular.TamamlaAsync(id, dto?.MuayeneNotu, Kullanici));

    [HttpPut("{id:int}/muayene-notu")]
    public async Task<IActionResult> MuayeneNotuKaydet(int id, [FromBody] MuayeneNotuApiDto dto) =>
        Sonuc(await _randevular.MuayeneNotuKaydetAsync(id, dto.Metin, Kullanici));
}
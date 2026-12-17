using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/hayvanlar")]
public class HayvanlarApiController : ApiControllerBase
{
    private readonly IAsiService _asilar;

    public HayvanlarApiController(IAsiService asilar)
    {
        _asilar = asilar;
    }

    // GET /api/hayvanlar/1/asi-takvimi
    // Üye yalnızca kendi hayvanını görür; erişimi olmayan hayvan için 404 döner.
    [HttpGet("{id:int}/asi-takvimi")]
    public async Task<IActionResult> AsiTakvimi(int id) =>
        Sonuc(await _asilar.TakvimGetirAsync(id, Kullanici));
}

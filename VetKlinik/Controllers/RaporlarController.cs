using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class RaporlarController : Controller
{
    // Sayfa yalnızca iskeleti döndürür; veriyi tarayıcıdaki jQuery REST API'den çeker
    public IActionResult Index() => View();
}

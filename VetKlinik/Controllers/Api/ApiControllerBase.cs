using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Tüm API denetleyicilerinin tabanı: yalnızca Bearer token kabul edilir.
// Kimlik yoksa 401, yetki yoksa 403 döner (çerez yönlendirmesi olmaz).
[ApiController]
[Authorize(AuthenticationSchemes = ApiSemalari.Bearer)]
public abstract class ApiControllerBase : ControllerBase
{
    protected KullaniciBaglami Kullanici => KullaniciBaglami.Olustur(User);

    // Servis sonucunu HTTP yanıtına çevirir
    protected IActionResult Sonuc<T>(IslemSonucu<T> sonuc) =>
        sonuc.Basarili ? Ok(sonuc.Veri) : Hata(sonuc.Tur, sonuc.Mesaj);

    protected IActionResult Hata(HataTuru tur, string mesaj)
    {
        var (kod, baslik) = tur switch
        {
            HataTuru.Gecersiz => (400, "Geçersiz istek"),
            HataTuru.Yasak => (403, "Bu işlem için yetkiniz yok"),
            HataTuru.Bulunamadi => (404, "Kayıt bulunamadı"),
            HataTuru.Cakisma => (409, "Çakışma"),
            _ => (500, "Beklenmeyen hata")
        };
        return Problem(statusCode: kod, title: baslik, detail: mesaj);
    }
}
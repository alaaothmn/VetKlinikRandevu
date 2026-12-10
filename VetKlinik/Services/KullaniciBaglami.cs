using System.Security.Claims;
using VetKlinik.Data;

namespace VetKlinik.Services;

public class KullaniciBaglami
{
    public string? Id { get; init; }
    public bool YoneticiMi { get; init; }
    public bool VeterinerMi { get; init; }

    public bool GirisYapmisMi => !string.IsNullOrEmpty(Id);

    public static KullaniciBaglami Olustur(ClaimsPrincipal kullanici) => new()
    {
        Id = kullanici.FindFirstValue(ClaimTypes.NameIdentifier),
        YoneticiMi = kullanici.IsInRole(Roller.Admin),
        VeterinerMi = kullanici.IsInRole(Roller.Veteriner)
    };
}

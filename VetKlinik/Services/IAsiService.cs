using VetKlinik.Dtos;

namespace VetKlinik.Services;

public interface IAsiService
{
    Task<IslemSonucu<AsiTakvimiDto>> TakvimGetirAsync(int evcilHayvanId, KullaniciBaglami kullanici);

    // MCP aracı için: "Pamuk'un aşı takvimi". Yalnızca kullanıcının erişebildiği hayvanlar arasında arar.
    Task<IslemSonucu<AsiTakvimiDto>> HayvanAdiylaTakvimGetirAsync(string hayvanAdi, KullaniciBaglami kullanici);

    Task<IslemSonucu<AsiKaydiDto>> KayitGetirAsync(int asiKaydiId, KullaniciBaglami kullanici);
    Task<bool> YazmaYetkisiVarMiAsync(int evcilHayvanId, KullaniciBaglami kullanici);

    Task<IslemSonucu<AsiKaydiDto>> EkleAsync(AsiKaydiYazDto dto, KullaniciBaglami kullanici);
    Task<IslemSonucu<AsiKaydiDto>> GuncelleAsync(int asiKaydiId, AsiKaydiYazDto dto, KullaniciBaglami kullanici);
    Task<IslemSonucu<bool>> SilAsync(int asiKaydiId, KullaniciBaglami kullanici);
}
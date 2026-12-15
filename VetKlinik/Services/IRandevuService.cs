using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IRandevuService
{
    Task<IslemSonucu<List<UygunVeterinerDto>>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih);
    Task<IslemSonucu<RandevuDto>> OlusturAsync(RandevuOlusturDto talep, KullaniciBaglami kullanici);
    Task<IslemSonucu<RandevuDto>> GetirAsync(int randevuId, KullaniciBaglami kullanici);
    Task<List<RandevuDto>> ListeleAsync(KullaniciBaglami kullanici, RandevuDurumu? durum = null);

    Task<IslemSonucu<RandevuDto>> OnaylaAsync(int randevuId, KullaniciBaglami kullanici);
    Task<IslemSonucu<RandevuDto>> ReddetAsync(int randevuId, KullaniciBaglami kullanici);
    Task<IslemSonucu<RandevuDto>> IptalEtAsync(int randevuId, KullaniciBaglami kullanici);
    Task<IslemSonucu<RandevuDto>> TamamlaAsync(int randevuId, string? muayeneNotu, KullaniciBaglami kullanici);
    Task<IslemSonucu<RandevuDto>> MuayeneNotuKaydetAsync(int randevuId, string metin, KullaniciBaglami kullanici);
}
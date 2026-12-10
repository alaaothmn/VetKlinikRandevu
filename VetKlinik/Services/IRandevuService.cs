using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IRandevuService
{
    Task<IslemSonucu<List<UygunVeterinerDto>>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih);
    Task<IslemSonucu<RandevuDto>> OlusturAsync(RandevuOlusturDto talep, KullaniciBaglami kullanici);
    Task<IslemSonucu<RandevuDto>> GetirAsync(int randevuId, KullaniciBaglami kullanici);
    Task<List<RandevuDto>> ListeleAsync(KullaniciBaglami kullanici, RandevuDurumu? durum = null);
}
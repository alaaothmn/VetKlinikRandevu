using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;

namespace VetKlinik.Services;

public partial class AsiService
{
    // Bu hayvana aşı kaydı yazabilir mi? (düğmeleri göstermek için)
    public async Task<bool> YazmaYetkisiVarMiAsync(int evcilHayvanId, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi || !YazabilirRolMu(kullanici))
            return false;

        return await GorunurHayvanlar(kullanici, yazma: true).AnyAsync(h => h.Id == evcilHayvanId);
    }

    // Tek aşı kaydı (kullanıcı hayvanı okuyabiliyorsa)
    public async Task<IslemSonucu<AsiKaydiDto>> KayitGetirAsync(int asiKaydiId, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata<AsiKaydiDto>(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        var hayvanId = await _context.AsiKayitlari.AsNoTracking()
            .Where(a => a.Id == asiKaydiId)
            .Select(a => (int?)a.EvcilHayvanId)
            .FirstOrDefaultAsync();

        if (hayvanId == null)
            return Hata<AsiKaydiDto>(HataTuru.Bulunamadi, "Aşı kaydı bulunamadı.");

        var hayvan = await GorunurHayvanlar(kullanici, yazma: false).AsNoTracking()
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == hayvanId.Value);

        // Başkasının hayvanı için de "bulunamadı" döneriz
        if (hayvan == null)
            return Hata<AsiKaydiDto>(HataTuru.Bulunamadi, "Aşı kaydı bulunamadı.");

        var takvim = TakvimOlustur(hayvan, hayvan.AsiKayitlari.ToList());
        return IslemSonucu<AsiKaydiDto>.Basari(takvim.Gecmis.First(d => d.Id == asiKaydiId));
    }
}
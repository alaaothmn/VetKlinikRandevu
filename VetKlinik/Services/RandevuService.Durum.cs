using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public partial class RandevuService
{
    private const int MuayeneNotuEnFazlaKarakter = 2000;

    private static bool YonetebilirMi(KullaniciBaglami kullanici) =>
        kullanici.YoneticiMi || kullanici.VeterinerMi;

    private Task<RandevuDto> DtoGetirAsync(int randevuId) =>
        _context.Randevular.AsNoTracking()
            .Where(r => r.Id == randevuId)
            .Select(RandevuDto.Projeksiyon)
            .FirstAsync();

    // Yalnızca kullanıcının görebildiği randevular arasından, değiştirilebilir (izlenen) kayıt getirir
    private Task<Randevu?> GorunurRandevuBulAsync(int randevuId, KullaniciBaglami kullanici) =>
        GorunurRandevular(kullanici)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

    // ---------------------------------------------------------------
    // Onayla: Bekliyor -> Onaylandı (admin veya ilgili veteriner)
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<RandevuDto>> OnaylaAsync(int randevuId, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        if (!YonetebilirMi(kullanici))
            return Hata(HataTuru.Yasak, "Randevuları yalnızca veteriner veya yönetici onaylayabilir.");

        var randevu = await GorunurRandevuBulAsync(randevuId, kullanici);
        if (randevu == null)
            return Hata(HataTuru.Bulunamadi, "Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return Hata(HataTuru.Cakisma,
                $"Yalnızca bekleyen randevular onaylanabilir. Bu randevu '{randevu.Durum.Adi()}' durumunda.");

        if (randevu.BaslangicZamani <= Simdi)
            return Hata(HataTuru.Gecersiz,
                "Başlangıç saati geçmiş bir randevu onaylanamaz. Reddedebilirsiniz.");

        randevu.Durum = RandevuDurumu.Onaylandi;
        await _context.SaveChangesAsync();

        return IslemSonucu<RandevuDto>.Basari(await DtoGetirAsync(randevu.Id), "Randevu onaylandı.");
    }

    // ---------------------------------------------------------------
    // Reddet: Bekliyor -> Reddedildi (admin veya ilgili veteriner)
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<RandevuDto>> ReddetAsync(int randevuId, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        if (!YonetebilirMi(kullanici))
            return Hata(HataTuru.Yasak, "Randevuları yalnızca veteriner veya yönetici reddedebilir.");

        var randevu = await GorunurRandevuBulAsync(randevuId, kullanici);
        if (randevu == null)
            return Hata(HataTuru.Bulunamadi, "Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return Hata(HataTuru.Cakisma,
                $"Yalnızca bekleyen randevular reddedilebilir. Bu randevu '{randevu.Durum.Adi()}' durumunda.");

        randevu.Durum = RandevuDurumu.Reddedildi;
        await _context.SaveChangesAsync();

        return IslemSonucu<RandevuDto>.Basari(await DtoGetirAsync(randevu.Id), "Randevu reddedildi.");
    }

    // ---------------------------------------------------------------
    // İptal: Bekliyor veya Onaylandı -> İptal Edildi
    // (sahibi olan üye, admin veya ilgili veteriner)
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<RandevuDto>> IptalEtAsync(int randevuId, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        // GorunurRandevular zaten rolüne göre filtreler: üye yalnızca kendi hayvanlarının randevusunu bulur
        var randevu = await GorunurRandevuBulAsync(randevuId, kullanici);
        if (randevu == null)
            return Hata(HataTuru.Bulunamadi, "Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
            return Hata(HataTuru.Cakisma,
                $"Bu randevu '{randevu.Durum.Adi()}' durumunda olduğu için iptal edilemez.");

        if (randevu.BaslangicZamani <= Simdi)
            return Hata(HataTuru.Gecersiz, "Başlamış veya geçmiş bir randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _context.SaveChangesAsync();

        return IslemSonucu<RandevuDto>.Basari(await DtoGetirAsync(randevu.Id), "Randevu iptal edildi.");
    }

    // ---------------------------------------------------------------
    // Tamamla: Onaylandı -> Tamamlandı (isteğe bağlı muayene notuyla)
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<RandevuDto>> TamamlaAsync(
        int randevuId, string? muayeneNotu, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        if (!YonetebilirMi(kullanici))
            return Hata(HataTuru.Yasak, "Randevuları yalnızca veteriner veya yönetici tamamlayabilir.");

        var randevu = await GorunurRandevuBulAsync(randevuId, kullanici);
        if (randevu == null)
            return Hata(HataTuru.Bulunamadi, "Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Onaylandi)
            return Hata(HataTuru.Cakisma,
                $"Yalnızca onaylanmış randevular tamamlanabilir. Bu randevu '{randevu.Durum.Adi()}' durumunda.");

        if (randevu.BaslangicZamani > Simdi)
            return Hata(HataTuru.Gecersiz,
                $"Randevu saati ({SaatMetni(randevu.BaslangicZamani)}) gelmeden tamamlandı olarak işaretlenemez.");

        var not = muayeneNotu?.Trim();
        if (!string.IsNullOrEmpty(not) && not.Length > MuayeneNotuEnFazlaKarakter)
            return Hata(HataTuru.Gecersiz,
                $"Muayene notu en fazla {MuayeneNotuEnFazlaKarakter} karakter olabilir.");

        randevu.Durum = RandevuDurumu.Tamamlandi;

        if (!string.IsNullOrEmpty(not))
        {
            randevu.MuayeneNotu = new MuayeneNotu
            {
                Metin = not,
                OlusturmaZamani = Simdi
            };
        }

        await _context.SaveChangesAsync();

        return IslemSonucu<RandevuDto>.Basari(await DtoGetirAsync(randevu.Id), "Randevu tamamlandı.");
    }

    // ---------------------------------------------------------------
    // Muayene notu ekle veya güncelle (yalnızca tamamlanmış randevu)
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<RandevuDto>> MuayeneNotuKaydetAsync(
        int randevuId, string metin, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        if (!YonetebilirMi(kullanici))
            return Hata(HataTuru.Yasak, "Muayene notunu yalnızca veteriner veya yönetici girebilir.");

        var not = metin?.Trim();
        if (string.IsNullOrEmpty(not))
            return Hata(HataTuru.Gecersiz, "Muayene notu boş olamaz.");

        if (not.Length > MuayeneNotuEnFazlaKarakter)
            return Hata(HataTuru.Gecersiz,
                $"Muayene notu en fazla {MuayeneNotuEnFazlaKarakter} karakter olabilir.");

        var randevu = await GorunurRandevuBulAsync(randevuId, kullanici);
        if (randevu == null)
            return Hata(HataTuru.Bulunamadi, "Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Tamamlandi)
            return Hata(HataTuru.Cakisma,
                "Muayene notu yalnızca tamamlanmış randevulara girilebilir.");

        if (randevu.MuayeneNotu != null)
        {
            randevu.MuayeneNotu.Metin = not;
        }
        else
        {
            randevu.MuayeneNotu = new MuayeneNotu
            {
                Metin = not,
                OlusturmaZamani = Simdi
            };
        }

        await _context.SaveChangesAsync();

        return IslemSonucu<RandevuDto>.Basari(await DtoGetirAsync(randevu.Id), "Muayene notu kaydedildi.");
    }
}
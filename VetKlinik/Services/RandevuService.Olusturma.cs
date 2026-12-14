using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public partial class RandevuService
{
    // ---------------------------------------------------------------
    // Randevu oluşturma: tüm iş kuralları burada kontrol edilir
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<RandevuDto>> OlusturAsync(RandevuOlusturDto talep, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata(HataTuru.Yasak, "Randevu almak için giriş yapmalısınız.");

        if (kullanici.VeterinerMi && !kullanici.YoneticiMi)
            return Hata(HataTuru.Yasak, "Veteriner hesabıyla randevu oluşturulamaz.");

        if (talep.Baslangic == default)
            return Hata(HataTuru.Gecersiz, "Randevu tarihi ve saati belirtilmelidir.");

        // Saniye ve alt birimleri at (randevular dakika hassasiyetinde)
        var baslangic = new DateTime(talep.Baslangic.Ticks - talep.Baslangic.Ticks % TimeSpan.TicksPerMinute);

        await OlusturmaKilidi.WaitAsync();
        try
        {
            return await KilitAltindaOlusturAsync(talep, baslangic, kullanici);
        }
        finally
        {
            OlusturmaKilidi.Release();
        }
    }

    private async Task<IslemSonucu<RandevuDto>> KilitAltindaOlusturAsync(
        RandevuOlusturDto talep, DateTime baslangic, KullaniciBaglami kullanici)
    {
        var kullaniciId = kullanici.Id;

        // 1) Hayvan: üye yalnızca kendi hayvanını seçebilir, admin herkesinkini.
        //    Başkasının hayvanı için "bulunamadı" döneriz (varlığını sızdırmayız).
        var hayvanSorgusu = _context.EvcilHayvanlar.AsNoTracking()
            .Where(h => h.Id == talep.EvcilHayvanId);
        if (!kullanici.YoneticiMi)
            hayvanSorgusu = hayvanSorgusu.Where(h => h.SahipId == kullaniciId);

        var hayvan = await hayvanSorgusu
            .Select(h => new { h.Id, h.Ad })
            .FirstOrDefaultAsync();
        if (hayvan == null)
            return Hata(HataTuru.Bulunamadi, "Evcil hayvan bulunamadı.");

        // 2) Hizmet
        var hizmet = await _context.Hizmetler.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == talep.HizmetId && h.Aktif);
        if (hizmet == null)
            return Hata(HataTuru.Bulunamadi, "Hizmet bulunamadı veya şu anda verilmiyor.");

        // 3) Veteriner ve bu hizmeti verip vermediği
        var hizmetId = hizmet.Id;
        var veteriner = await _context.Veterinerler.AsNoTracking()
            .Where(v => v.Id == talep.VeterinerId && v.Aktif)
            .Select(v => new
            {
                v.Id,
                AdSoyad = v.ApplicationUser.AdSoyad,
                HizmetVerir = v.Hizmetler.Any(h => h.Id == hizmetId)
            })
            .FirstOrDefaultAsync();
        if (veteriner == null)
            return Hata(HataTuru.Bulunamadi, "Veteriner bulunamadı veya aktif değil.");
        if (!veteriner.HizmetVerir)
            return Hata(HataTuru.Gecersiz, $"{veteriner.AdSoyad}, '{hizmet.Ad}' hizmetini vermiyor.");

        // 4) Zaman kontrolleri
        var tarihHatasi = TarihKontrol(DateOnly.FromDateTime(baslangic));
        if (tarihHatasi != null)
            return Hata(HataTuru.Gecersiz, tarihHatasi);

        if (baslangic <= Simdi)
            return Hata(HataTuru.Gecersiz, "Geçmiş bir saate randevu alınamaz.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date)
            return Hata(HataTuru.Gecersiz, "Randevu aynı gün içinde bitmelidir.");

        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);
        var zamanMetni = $"{SaatMetni(baslangic)}-{SaatMetni(bitis)}";

        // 5) Klinik çalışma saatleri
        var klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync();
        if (klinik == null)
            return Hata(HataTuru.Gecersiz, "Klinik bilgisi tanımlanmamış.");

        if (basSaat < klinik.AcilisSaati || bitSaat > klinik.KapanisSaati)
            return Hata(HataTuru.Gecersiz,
                $"Seçilen saat ({zamanMetni}) klinik çalışma saatleri " +
                $"({SaatMetni(klinik.AcilisSaati)}-{SaatMetni(klinik.KapanisSaati)}) dışında. " +
                $"'{hizmet.Ad}' hizmeti {hizmet.SureDakika} dakika sürüyor.");

        // 6) Hekimin o günkü müsaitlik aralıkları (randevu tek bir aralığa sığmalı)
        var gun = baslangic.DayOfWeek;
        var veterinerId = veteriner.Id;
        var gunAraliklari = await _context.Musaitlikler.AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId && m.Gun == gun)
            .Select(m => new { m.BaslangicSaati, m.BitisSaati })
            .ToListAsync();

        if (!gunAraliklari.Any(m => m.BaslangicSaati <= basSaat && m.BitisSaati >= bitSaat))
        {
            var calisma = gunAraliklari.Count == 0
                ? "o gün çalışmıyor"
                : "o gün şu saatlerde çalışıyor: " + string.Join(", ",
                    gunAraliklari.OrderBy(m => m.BaslangicSaati)
                        .Select(m => $"{SaatMetni(m.BaslangicSaati)}-{SaatMetni(m.BitisSaati)}"));

            return Hata(HataTuru.Gecersiz,
                $"{veteriner.AdSoyad} seçilen saatte ({zamanMetni}) müsait değil; {calisma}.");
        }

        // 7) Hekim çakışması (Bekliyor ve Onaylandı randevular saati kapatır)
        var hekimCakisma = await _context.Randevular.AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId
                        && SaatiKapatanDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani < bitis
                        && r.BitisZamani > baslangic)
            .OrderBy(r => r.BaslangicZamani)
            .Select(r => new { r.BaslangicZamani, r.BitisZamani })
            .FirstOrDefaultAsync();

        if (hekimCakisma != null)
            return Hata(HataTuru.Cakisma,
                $"{veteriner.AdSoyad} seçilen saatte ({zamanMetni}) dolu; " +
                $"{SaatMetni(hekimCakisma.BaslangicZamani)}-{SaatMetni(hekimCakisma.BitisZamani)} " +
                "arasında başka bir randevusu var. Lütfen başka bir saat veya hekim seçiniz.");

        // 8) Hayvan çakışması (farklı hekimde bile aynı saatte iki randevu olmaz)
        var hayvanId = hayvan.Id;
        var hayvanCakisma = await _context.Randevular.AsNoTracking()
            .AnyAsync(r => r.EvcilHayvanId == hayvanId
                           && SaatiKapatanDurumlar.Contains(r.Durum)
                           && r.BaslangicZamani < bitis
                           && r.BitisZamani > baslangic);

        if (hayvanCakisma)
            return Hata(HataTuru.Cakisma,
                $"{hayvan.Ad} için bu saatte ({zamanMetni}) başka bir randevu bulunuyor.");

        // 9) Kayıt: süre ve ücret o anki hizmetten kopyalanır, durum her zaman "Bekliyor"
        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerId = veteriner.Id,
            BaslangicZamani = baslangic,
            BitisZamani = bitis,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturmaZamani = Simdi
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        var dto = await _context.Randevular.AsNoTracking()
            .Where(r => r.Id == randevu.Id)
            .Select(RandevuDto.Projeksiyon)
            .FirstAsync();

        return IslemSonucu<RandevuDto>.Basari(dto,
            "Randevu talebiniz alındı. Veteriner onayından sonra kesinleşecektir.");
    }

    // ---------------------------------------------------------------
    // Tek randevu getirme (yalnızca kullanıcının görebildikleri arasından)
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<RandevuDto>> GetirAsync(int randevuId, KullaniciBaglami kullanici)
    {
        if (!kullanici.GirisYapmisMi)
            return Hata(HataTuru.Yasak, "Bu işlem için giriş yapmalısınız.");

        var dto = await GorunurRandevular(kullanici).AsNoTracking()
            .Where(r => r.Id == randevuId)
            .Select(RandevuDto.Projeksiyon)
            .FirstOrDefaultAsync();

        // Başkasının randevusu için de "bulunamadı" döneriz (id tahminine karşı)
        if (dto == null)
            return Hata(HataTuru.Bulunamadi, "Randevu bulunamadı.");

        return IslemSonucu<RandevuDto>.Basari(dto);
    }

    // ---------------------------------------------------------------
    // Randevu listesi (admin hepsini, veteriner kendininkini, üye hayvanlarınınkini görür)
    // ---------------------------------------------------------------
    public async Task<List<RandevuDto>> ListeleAsync(KullaniciBaglami kullanici, RandevuDurumu? durum = null)
    {
        var sorgu = GorunurRandevular(kullanici).AsNoTracking();

        if (durum.HasValue)
            sorgu = sorgu.Where(r => r.Durum == durum.Value);

        return await sorgu
            .OrderByDescending(r => r.BaslangicZamani)
            .Select(RandevuDto.Projeksiyon)
            .ToListAsync();
    }
}
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public static class RandevuKurallari
{
    public const int SlotAraligiDakika = 15;
    public const int MaksimumGunIleri = 60;
}

public partial class RandevuService : IRandevuService
{
    // Bu durumdaki randevular hekimin ve hayvanın saatini kapatır
    private static readonly RandevuDurumu[] SaatiKapatanDurumlar =
        { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    // Aynı anda gelen iki isteğin "kontrol et + kaydet" işlemi birbirine karışmasın
    private static readonly SemaphoreSlim OlusturmaKilidi = new(1, 1);

    private readonly ApplicationDbContext _context;

    public RandevuService(ApplicationDbContext context)
    {
        _context = context;
    }

    private static DateTime Simdi => DateTime.Now;

    private static string SaatMetni(TimeOnly saat) =>
        saat.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static string SaatMetni(DateTime zaman) =>
        zaman.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static IslemSonucu<RandevuDto> Hata(HataTuru tur, string mesaj) =>
        IslemSonucu<RandevuDto>.Hata(tur, mesaj);

    private static string? TarihKontrol(DateOnly tarih)
    {
        var bugun = DateOnly.FromDateTime(Simdi);

        if (tarih < bugun)
            return "Geçmiş bir tarih için randevu alınamaz.";

        if (tarih > bugun.AddDays(RandevuKurallari.MaksimumGunIleri))
            return $"En fazla {RandevuKurallari.MaksimumGunIleri} gün sonrası için randevu alınabilir.";

        return null;
    }

    // Kullanıcının rolüne göre görebileceği randevular (yetki kontrolü tek yerde)
    private IQueryable<Randevu> GorunurRandevular(KullaniciBaglami kullanici)
    {
        var sorgu = _context.Randevular.AsQueryable();

        if (!kullanici.GirisYapmisMi)
            return sorgu.Where(r => false);

        if (kullanici.YoneticiMi)
            return sorgu;

        var kullaniciId = kullanici.Id;

        if (kullanici.VeterinerMi)
            return sorgu.Where(r => r.Veteriner.ApplicationUserId == kullaniciId);

        return sorgu.Where(r => r.EvcilHayvan.SahipId == kullaniciId);
    }

    // ---------------------------------------------------------------
    // Uygun saatler: seçilen hizmet ve gün için boş hekim/saat listesi
    // ---------------------------------------------------------------
    public async Task<IslemSonucu<List<UygunVeterinerDto>>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var hizmet = await _context.Hizmetler.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet == null)
            return IslemSonucu<List<UygunVeterinerDto>>.Hata(
                HataTuru.Bulunamadi, "Hizmet bulunamadı veya şu anda verilmiyor.");

        var tarihHatasi = TarihKontrol(tarih);
        if (tarihHatasi != null)
            return IslemSonucu<List<UygunVeterinerDto>>.Hata(HataTuru.Gecersiz, tarihHatasi);

        var klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync();
        if (klinik == null)
            return IslemSonucu<List<UygunVeterinerDto>>.Hata(
                HataTuru.Gecersiz, "Klinik bilgisi tanımlanmamış.");

        var gun = tarih.DayOfWeek;
        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = gunBaslangic.AddDays(1);
        var simdi = Simdi;

        // Hizmeti veren aktif hekimler ve o günkü çalışma aralıkları
        var veterinerler = await _context.Veterinerler.AsNoTracking()
            .Where(v => v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.ApplicationUser.AdSoyad)
            .Select(v => new
            {
                v.Id,
                AdSoyad = v.ApplicationUser.AdSoyad,
                Uzmanlik = v.UzmanlikAlanlari.Select(u => u.Ad).ToList(),
                Araliklar = v.Musaitlikler
                    .Where(m => m.Gun == gun)
                    .Select(m => new { m.BaslangicSaati, m.BitisSaati })
                    .ToList()
            })
            .ToListAsync();

        var vetIdleri = veterinerler.Select(v => v.Id).ToList();

        // O gün bu hekimlerin saatini kapatan randevular
        var mesgulRandevular = await _context.Randevular.AsNoTracking()
            .Where(r => vetIdleri.Contains(r.VeterinerId)
                        && SaatiKapatanDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani >= gunBaslangic
                        && r.BaslangicZamani < gunBitis)
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.BitisZamani })
            .ToListAsync();

        var sonuc = new List<UygunVeterinerDto>();

        foreach (var vet in veterinerler)
        {
            var vetRandevulari = mesgulRandevular.Where(r => r.VeterinerId == vet.Id).ToList();
            var saatler = new SortedSet<DateTime>();

            foreach (var aralik in vet.Araliklar)
            {
                // Klinik saatleri dışına taşan kısım kırpılır
                var bas = aralik.BaslangicSaati > klinik.AcilisSaati ? aralik.BaslangicSaati : klinik.AcilisSaati;
                var bit = aralik.BitisSaati < klinik.KapanisSaati ? aralik.BitisSaati : klinik.KapanisSaati;
                if (bit <= bas)
                    continue;

                var aday = tarih.ToDateTime(bas);
                var sinir = tarih.ToDateTime(bit);

                // Hizmet süresi aralığa sığdığı sürece 15 dakikalık adımlarla ilerle
                while (aday.AddMinutes(hizmet.SureDakika) <= sinir)
                {
                    var adayBaslangic = aday;
                    var adayBitis = aday.AddMinutes(hizmet.SureDakika);

                    var bosMu = adayBaslangic > simdi
                                && !vetRandevulari.Any(r => r.BaslangicZamani < adayBitis
                                                            && r.BitisZamani > adayBaslangic);
                    if (bosMu)
                        saatler.Add(adayBaslangic);

                    aday = aday.AddMinutes(RandevuKurallari.SlotAraligiDakika);
                }
            }

            if (saatler.Count > 0)
            {
                sonuc.Add(new UygunVeterinerDto
                {
                    VeterinerId = vet.Id,
                    AdSoyad = vet.AdSoyad,
                    UzmanlikAlanlari = vet.Uzmanlik,
                    Saatler = saatler.Select(s => SaatMetni(s)).ToList()
                });
            }
        }

        var mesaj = sonuc.Count == 0 ? "Seçilen gün için uygun saat bulunamadı." : string.Empty;
        return IslemSonucu<List<UygunVeterinerDto>>.Basari(sonuc, mesaj);
    }
}
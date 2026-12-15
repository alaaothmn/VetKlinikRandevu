using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Sunum ve test için örnek randevular ve ikinci evcil hayvan.
// Tarihler uygulamanın ilk açıldığı güne göre hesaplanır.
public static class DemoVeriSeed
{
    public static async Task EkleAsync(ApplicationDbContext context)
    {
        var uye = await context.Users.FirstOrDefaultAsync(u => u.Email == SeedData.UyeEposta);
        var veteriner = await context.Veterinerler.OrderBy(v => v.Id).FirstOrDefaultAsync();
        if (uye == null || veteriner == null)
            return;

        var veterinerId = veteriner.Id;

        // İkinci evcil hayvan: Pamuk'tan farklı bir aşı durumu göstermek için
        var karabas = await context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.SahipId == uye.Id && h.Ad == "Karabaş");

        if (karabas == null)
        {
            karabas = new EvcilHayvan
            {
                SahipId = uye.Id,
                Ad = "Karabaş",
                Tur = "Köpek",
                Irk = "Golden Retriever",
                DogumTarihi = new DateOnly(2021, 6, 1),
                Kilo = 28.5m,
                AsiKayitlari = new List<AsiKaydi>
                {
                    // Sonraki doz tarihi geçmiş: "Gecikmiş" olarak görünür
                    new AsiKaydi
                    {
                        AsiAdi = "Karma Aşı",
                        YapildigiTarih = new DateOnly(2025, 11, 1),
                        SonrakiDozTarihi = new DateOnly(2026, 11, 1)
                    },
                    new AsiKaydi
                    {
                        AsiAdi = "Kuduz Aşısı",
                        YapildigiTarih = new DateOnly(2026, 1, 15),
                        SonrakiDozTarihi = new DateOnly(2027, 1, 15)
                    }
                }
            };

            context.EvcilHayvanlar.Add(karabas);
            await context.SaveChangesAsync();
        }

        // Randevular yalnızca hiç randevu yokken eklenir (tekrar çalışınca çoğalmaz)
        if (await context.Randevular.AnyAsync())
            return;

        var pamuk = await context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.SahipId == uye.Id && h.Ad == "Pamuk");

        var hizmetler = await context.Hizmetler.ToListAsync();
        var muayene = hizmetler.FirstOrDefault(h => h.Ad == "Muayene");
        var asi = hizmetler.FirstOrDefault(h => h.Ad == "Aşı");
        var disTemizligi = hizmetler.FirstOrDefault(h => h.Ad == "Diş Temizliği");
        var tiras = hizmetler.FirstOrDefault(h => h.Ad == "Tıraş ve Bakım");

        if (pamuk == null || muayene == null || asi == null || disTemizligi == null || tiras == null)
            return;

        Randevu Yeni(EvcilHayvan hayvan, Hizmet hizmet, DateTime baslangic,
                     RandevuDurumu durum, string? muayeneNotu = null)
        {
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);

            var randevu = new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                HizmetId = hizmet.Id,
                VeterinerId = veterinerId,
                BaslangicZamani = baslangic,
                BitisZamani = bitis,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = durum,
                OlusturmaZamani = baslangic < DateTime.Now ? baslangic.AddDays(-3) : DateTime.Now
            };

            if (muayeneNotu != null)
            {
                randevu.MuayeneNotu = new MuayeneNotu
                {
                    Metin = muayeneNotu,
                    OlusturmaZamani = bitis
                };
            }

            return randevu;
        }

        context.Randevular.AddRange(
            // Tamamlanmış randevular (muayene notlu)
            Yeni(pamuk, disTemizligi, OncekiIsGunu(5).AddHours(9), RandevuDurumu.Tamamlandi,
                "Diş taşı temizliği yapıldı. Diş etlerinde hafif kızarıklık var. Evde diş bakımı önerildi."),
            Yeni(pamuk, muayene, OncekiIsGunu(3).AddHours(10), RandevuDurumu.Tamamlandi,
                "Genel muayene yapıldı. Ateş ve kilo normal. Mevsimsel tüy dökülmesi dışında bulgu yok. 6 ay sonra kontrol önerilir."),

            // Reddedilmiş randevu (saati bloke etmez)
            Yeni(karabas, tiras, OncekiIsGunu(2).AddHours(11), RandevuDurumu.Reddedildi),

            // Onaylı ama saati geçmiş: veteriner "Tamamla" butonunu deneyebilir
            Yeni(pamuk, asi, OncekiIsGunu(1).AddHours(14), RandevuDurumu.Onaylandi),

            // Gelecekteki randevular
            Yeni(karabas, muayene, SonrakiIsGunu(1).AddHours(10), RandevuDurumu.Bekliyor),
            Yeni(pamuk, tiras, SonrakiIsGunu(2).AddHours(14), RandevuDurumu.Onaylandi));

        await context.SaveChangesAsync();
    }

    // Bugünden geriye doğru n. iş günü (saat 00:00)
    private static DateTime OncekiIsGunu(int gunSayisi)
    {
        var tarih = DateTime.Today;
        while (gunSayisi > 0)
        {
            tarih = tarih.AddDays(-1);
            if (tarih.DayOfWeek != DayOfWeek.Saturday && tarih.DayOfWeek != DayOfWeek.Sunday)
                gunSayisi--;
        }
        return tarih;
    }

    // Bugünden ileriye doğru n. iş günü (saat 00:00)
    private static DateTime SonrakiIsGunu(int gunSayisi)
    {
        var tarih = DateTime.Today;
        while (gunSayisi > 0)
        {
            tarih = tarih.AddDays(1);
            if (tarih.DayOfWeek != DayOfWeek.Saturday && tarih.DayOfWeek != DayOfWeek.Sunday)
                gunSayisi--;
        }
        return tarih;
    }
}

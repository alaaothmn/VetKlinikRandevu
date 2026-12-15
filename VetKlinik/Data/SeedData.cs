using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class SeedData
{
    // Ödevde istenen admin hesabı
    public const string AdminEposta = "b231210563@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    // Demo hesapları (sunum ve test için)
    public const string VeterinerEposta = "veteriner@vetklinik.com";
    private const string VeterinerSifre = "vet123";

    public const string UyeEposta = "uye@vetklinik.com";
    private const string UyeSifre = "uye123";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // Veritabanı yoksa oluşturur, eksik migration varsa uygular
        await context.Database.MigrateAsync();

        // Roller
        foreach (var rol in Roller.Hepsi)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // Kullanıcılar
        await KullaniciOlusturAsync(userManager, AdminEposta, AdminSifre, "Sistem Yöneticisi", Roller.Admin);
        var veterinerKullanici = await KullaniciOlusturAsync(
            userManager, VeterinerEposta, VeterinerSifre, "Dr. Ayşe Yılmaz", Roller.Veteriner);
        var uyeKullanici = await KullaniciOlusturAsync(
            userManager, UyeEposta, UyeSifre, "Mehmet Demir", Roller.Uye);

        // Klinik (tek satır)
        if (!await context.Klinikler.AnyAsync())
        {
            context.Klinikler.Add(new Klinik
            {
                Ad = "Patili Dostlar Veteriner Kliniği",
                Adres = "Örnek Mah. Örnek Cad. No:1, Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeOnly(9, 0),
                KapanisSaati = new TimeOnly(18, 0)
            });
        }

        // Uzmanlık alanları
        if (!await context.UzmanlikAlanlari.AnyAsync())
        {
            context.UzmanlikAlanlari.AddRange(
                new UzmanlikAlani { Ad = "Küçük Hayvan" },
                new UzmanlikAlani { Ad = "Egzotik Hayvan" },
                new UzmanlikAlani { Ad = "Cerrahi" },
                new UzmanlikAlani { Ad = "Dermatoloji" },
                new UzmanlikAlani { Ad = "İç Hastalıkları" },
                new UzmanlikAlani { Ad = "Diş Hekimliği" });
        }

        // Örnek hizmetler
        if (!await context.Hizmetler.AnyAsync())
        {
            context.Hizmetler.AddRange(
                new Hizmet { Ad = "Muayene", Aciklama = "Genel sağlık muayenesi", SureDakika = 30, Ucret = 500m },
                new Hizmet { Ad = "Aşı", Aciklama = "Koruyucu aşı uygulaması", SureDakika = 15, Ucret = 350m },
                new Hizmet { Ad = "Kısırlaştırma", Aciklama = "Kısırlaştırma operasyonu", SureDakika = 90, Ucret = 2500m },
                new Hizmet { Ad = "Diş Temizliği", Aciklama = "Diş taşı temizliği", SureDakika = 45, Ucret = 1200m },
                new Hizmet { Ad = "Tıraş ve Bakım", Aciklama = "Tıraş, tırnak ve kulak bakımı", SureDakika = 60, Ucret = 600m });
        }

        // Veteriner profili aşağıda hizmetlere ve uzmanlık alanlarına bağlanacak,
        // o yüzden önce bunları kaydediyoruz.
        await context.SaveChangesAsync();

        // Örnek veteriner profili
        if (!await context.Veterinerler.AnyAsync(v => v.ApplicationUserId == veterinerKullanici.Id))
        {
            var veteriner = new Veteriner
            {
                ApplicationUserId = veterinerKullanici.Id,
                Aciklama = "Küçük hayvan hekimliği ve cerrahi alanında 8 yıllık deneyim.",
                Aktif = true,
                Hizmetler = await context.Hizmetler.ToListAsync(),
                UzmanlikAlanlari = await context.UzmanlikAlanlari
                    .Where(u => u.Ad == "Küçük Hayvan" || u.Ad == "Cerrahi")
                    .ToListAsync()
            };

            // Hafta içi 09:00-12:00 ve 13:00-17:00 (öğle arası var)
            var gunler = new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday
            };

            foreach (var gun in gunler)
            {
                veteriner.Musaitlikler.Add(new Musaitlik
                {
                    Gun = gun,
                    BaslangicSaati = new TimeOnly(9, 0),
                    BitisSaati = new TimeOnly(12, 0)
                });
                veteriner.Musaitlikler.Add(new Musaitlik
                {
                    Gun = gun,
                    BaslangicSaati = new TimeOnly(13, 0),
                    BitisSaati = new TimeOnly(17, 0)
                });
            }

            context.Veterinerler.Add(veteriner);
        }

        // Örnek evcil hayvan ve aşı kayıtları
        if (!await context.EvcilHayvanlar.AnyAsync(h => h.SahipId == uyeKullanici.Id))
        {
            context.EvcilHayvanlar.Add(new EvcilHayvan
            {
                SahipId = uyeKullanici.Id,
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Van Kedisi",
                DogumTarihi = new DateOnly(2022, 3, 15),
                Kilo = 4.2m,
                AsiKayitlari = new List<AsiKaydi>
                {
                    new AsiKaydi
                    {
                        AsiAdi = "Karma Aşı",
                        YapildigiTarih = new DateOnly(2025, 12, 20),
                        SonrakiDozTarihi = new DateOnly(2026, 12, 20)
                    },
                    new AsiKaydi
                    {
                        AsiAdi = "Kuduz Aşısı",
                        YapildigiTarih = new DateOnly(2026, 2, 10),
                        SonrakiDozTarihi = new DateOnly(2027, 2, 10)
                    }
                }
            });
        }

        await context.SaveChangesAsync();

        // Demo randevuları ve ikinci evcil hayvan
        await DemoVeriSeed.EkleAsync(context);
    }

    // Kullanıcı varsa onu döndürür, yoksa oluşturup role ekler
    private static async Task<ApplicationUser> KullaniciOlusturAsync(
        UserManager<ApplicationUser> userManager,
        string eposta, string sifre, string adSoyad, string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(eposta);
        if (kullanici != null)
            return kullanici;

        kullanici = new ApplicationUser
        {
            UserName = eposta,
            Email = eposta,
            EmailConfirmed = true,
            AdSoyad = adSoyad
        };

        var sonuc = await userManager.CreateAsync(kullanici, sifre);
        if (!sonuc.Succeeded)
        {
            throw new InvalidOperationException(
                $"{eposta} kullanıcısı oluşturulamadı: " +
                string.Join("; ", sonuc.Errors.Select(e => e.Description)));
        }

        await userManager.AddToRoleAsync(kullanici, rol);
        return kullanici;
    }
}
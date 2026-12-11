using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class SeedData
{
    // Ödevde istenen admin hesabı
    public const string AdminEposta = "b231210563@sakarya.edu.tr";
    private const string AdminSifre = "sau";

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

        // Admin kullanıcısı
        var admin = await userManager.FindByEmailAsync(AdminEposta);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEposta,
                Email = AdminEposta,
                EmailConfirmed = true,
                AdSoyad = "Sistem Yöneticisi"
            };

            var sonuc = await userManager.CreateAsync(admin, AdminSifre);
            if (!sonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    "Admin kullanıcısı oluşturulamadı: " +
                    string.Join("; ", sonuc.Errors.Select(e => e.Description)));
            }

            await userManager.AddToRoleAsync(admin, Roller.Admin);
        }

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

        await context.SaveChangesAsync();
    }
}
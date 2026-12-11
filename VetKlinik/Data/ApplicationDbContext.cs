using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tablolarını oluşturur

        // Veteriner <-> Kullanıcı (bire bir)
        builder.Entity<Veteriner>()
            .HasOne(v => v.ApplicationUser)
            .WithOne(u => u.VeterinerProfili)
            .HasForeignKey<Veteriner>(v => v.ApplicationUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Veteriner <-> Hizmet (çoka çok)
        builder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler);

        // Veteriner <-> Uzmanlık alanı (çoka çok)
        builder.Entity<Veteriner>()
            .HasMany(v => v.UzmanlikAlanlari)
            .WithMany(u => u.Veterinerler);

        builder.Entity<UzmanlikAlani>()
            .HasIndex(u => u.Ad)
            .IsUnique();

        // Müsaitlik -> Veteriner
        builder.Entity<Musaitlik>()
            .HasOne(m => m.Veteriner)
            .WithMany(v => v.Musaitlikler)
            .HasForeignKey(m => m.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Musaitlik>()
            .HasIndex(m => new { m.VeterinerId, m.Gun });

        // Evcil hayvan -> Sahip
        builder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip)
            .WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(h => h.SahipId)
            .OnDelete(DeleteBehavior.Restrict);

        // Aşı kaydı -> Evcil hayvan
        builder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(h => h.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevu -> Hayvan, Hizmet, Veteriner (silmeyi engelle)
        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });

        // Muayene notu <-> Randevu (bire bir)
        builder.Entity<MuayeneNotu>()
            .HasOne(m => m.Randevu)
            .WithOne(r => r.MuayeneNotu)
            .HasForeignKey<MuayeneNotu>(m => m.RandevuId)
            .OnDelete(DeleteBehavior.Cascade);

        // Para ve kilo hassasiyeti
        builder.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(10, 2);
        builder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);
        builder.Entity<EvcilHayvan>().Property(h => h.Kilo).HasPrecision(6, 2);
    }
}

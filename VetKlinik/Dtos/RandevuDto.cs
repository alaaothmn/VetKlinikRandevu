using System.Linq.Expressions;
using VetKlinik.Models;

namespace VetKlinik.Dtos;

public class RandevuDto
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string SahipAdSoyad { get; set; } = string.Empty;
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public RandevuDurumu Durum { get; set; }
    public string DurumAdi => Durum.Adi();
    public string? MuayeneNotu { get; set; }

    // Randevu -> RandevuDto dönüşümü (sorgu içinde çalışır)
    public static readonly Expression<Func<Randevu, RandevuDto>> Projeksiyon = r => new RandevuDto
    {
        Id = r.Id,
        EvcilHayvanId = r.EvcilHayvanId,
        EvcilHayvanAdi = r.EvcilHayvan.Ad,
        SahipAdSoyad = r.EvcilHayvan.Sahip.AdSoyad,
        HizmetId = r.HizmetId,
        HizmetAdi = r.Hizmet.Ad,
        VeterinerId = r.VeterinerId,
        VeterinerAdSoyad = r.Veteriner.ApplicationUser.AdSoyad,
        Baslangic = r.BaslangicZamani,
        Bitis = r.BitisZamani,
        SureDakika = r.SureDakika,
        Ucret = r.Ucret,
        Durum = r.Durum,
        MuayeneNotu = r.MuayeneNotu != null ? r.MuayeneNotu.Metin : null
    };
}
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;

    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;

    [Display(Name = "Başlangıç")]
    public DateTime BaslangicZamani { get; set; }

    // Başlangıç + hizmet süresi. Çakışma sorgusunu kolaylaştırmak için saklanır.
    [Display(Name = "Bitiş")]
    public DateTime BitisZamani { get; set; }

    // Randevu anındaki hizmet süresi ve ücreti (hizmet sonradan değişse de bozulmaz)
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [Display(Name = "Oluşturulma Zamanı")]
    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;

    public MuayeneNotu? MuayeneNotu { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100000 arasında olmalıdır.")]
    [DataType(DataType.Currency)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    // Bu hizmeti verebilen veterinerler (çoka çok)
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}

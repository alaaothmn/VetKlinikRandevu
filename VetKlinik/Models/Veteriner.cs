using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    // Giriş yapabilmesi için Identity kullanıcısına bağlı (ad soyad, e-posta, telefon orada)
    [Required]
    public string ApplicationUserId { get; set; } = string.Empty;
    public ApplicationUser ApplicationUser { get; set; } = null!;

    [StringLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir.")]
    [Display(Name = "Hakkında")]
    public string? Aciklama { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    [Display(Name = "Uzmanlık Alanları")]
    public ICollection<UzmanlikAlani> UzmanlikAlanlari { get; set; } = new List<UzmanlikAlani>();

    [Display(Name = "Verdiği Hizmetler")]
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}

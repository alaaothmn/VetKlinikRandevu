using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class MuayeneNotu
{
    public int Id { get; set; }

    public int RandevuId { get; set; }
    public Randevu Randevu { get; set; } = null!;

    [Required(ErrorMessage = "Muayene notu boş olamaz.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string Metin { get; set; } = string.Empty;

    [Display(Name = "Not Zamanı")]
    public DateTime OlusturmaZamani { get; set; } = DateTime.Now;
}

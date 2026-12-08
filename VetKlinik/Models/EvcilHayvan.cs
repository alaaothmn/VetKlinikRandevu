using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class EvcilHayvan : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser Sahip { get; set; } = null!;

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Hayvan adı en fazla 50 karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur (bilinmiyorsa 'Melez' yazınız).")]
    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // İsteğe bağlı fotoğraf (wwwroot altındaki göreli yol)
    [StringLength(260)]
    [Display(Name = "Fotoğraf")]
    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Doğum tarihi gelecekte olamaz.",
                new[] { nameof(DogumTarihi) });
        }
    }
}

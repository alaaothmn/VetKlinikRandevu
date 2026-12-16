using System.ComponentModel.DataAnnotations;
using VetKlinik.Dtos;

namespace VetKlinik.ViewModels;

public class AsiFormViewModel : IValidatableObject
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string? EvcilHayvanAdi { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly? YapildigiTarih { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi (isteğe bağlı)")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapildigiTarih.HasValue && YapildigiTarih.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Aşının yapıldığı tarih gelecekte olamaz.", new[] { nameof(YapildigiTarih) });
        }

        if (YapildigiTarih.HasValue && SonrakiDozTarihi.HasValue && SonrakiDozTarihi.Value <= YapildigiTarih.Value)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.", new[] { nameof(SonrakiDozTarihi) });
        }
    }
}

public class AsiSayfaViewModel
{
    public AsiTakvimiDto Takvim { get; set; } = new();
    public bool YazabilirMi { get; set; }
    public bool YoneticiMi { get; set; }
}
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class KlinikFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Klinik adı en fazla 150 karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:HH\\:mm}", ApplyFormatInEditMode = true)]
    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; } = new TimeOnly(9, 0);

    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:HH\\:mm}", ApplyFormatInEditMode = true)]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; } = new TimeOnly(18, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AcilisSaati.Minute % 15 != 0)
        {
            yield return new ValidationResult(
                "Saatler 15 dakikalık düzende olmalıdır (örn. 09:00, 09:15).",
                new[] { nameof(AcilisSaati) });
        }

        if (KapanisSaati.Minute % 15 != 0)
        {
            yield return new ValidationResult(
                "Saatler 15 dakikalık düzende olmalıdır (örn. 18:00, 18:15).",
                new[] { nameof(KapanisSaati) });
        }

        if (KapanisSaati <= AcilisSaati)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(KapanisSaati) });
        }
    }
}

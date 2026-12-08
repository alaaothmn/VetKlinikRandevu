using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Hekimin haftalık tekrar eden çalışma aralığı. Örnek: Pazartesi 09:00-12:00
public class Musaitlik : IValidatableObject
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly BaslangicSaati { get; set; } = new TimeOnly(9, 0);

    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly BitisSaati { get; set; } = new TimeOnly(17, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BitisSaati <= BaslangicSaati)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(BitisSaati) });
        }
    }
}

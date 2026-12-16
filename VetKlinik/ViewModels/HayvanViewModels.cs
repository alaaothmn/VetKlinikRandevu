using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Dtos;

namespace VetKlinik.ViewModels;

public static class HayvanYardimci
{
    public static string YasMetni(DateOnly dogum)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (dogum > bugun)
            return "-";

        var yil = bugun.Year - dogum.Year;
        var ay = bugun.Month - dogum.Month;
        if (bugun.Day < dogum.Day)
            ay--;
        if (ay < 0)
        {
            yil--;
            ay += 12;
        }

        if (yil <= 0)
            return ay <= 0 ? "1 aydan küçük" : $"{ay} ay";

        return ay == 0 ? $"{yil} yıl" : $"{yil} yıl {ay} ay";
    }
}

public class HayvanFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    // Yalnızca admin yeni hayvan eklerken kullanılır
    [Display(Name = "Hayvan Sahibi")]
    public string? SahipId { get; set; }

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

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 arasında olmalıdır.")]
    [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Fotoğraf (isteğe bağlı)")]
    public IFormFile? Fotograf { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    // Formda gösterim için (kullanıcıdan alınmaz)
    public string? MevcutFotograf { get; set; }
    public string? SahipAdi { get; set; }
    public bool AdminMi { get; set; }
    public List<SelectListItem> Sahipler { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi.HasValue)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            if (DogumTarihi.Value > bugun)
            {
                yield return new ValidationResult(
                    "Doğum tarihi gelecekte olamaz.", new[] { nameof(DogumTarihi) });
            }
            else if (DogumTarihi.Value < bugun.AddYears(-50))
            {
                yield return new ValidationResult(
                    "Doğum tarihi geçerli görünmüyor. Lütfen kontrol ediniz.", new[] { nameof(DogumTarihi) });
            }
        }
    }
}

public class HayvanListeSatiri
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string Irk { get; set; } = string.Empty;
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }
    public string? FotografYolu { get; set; }
    public string SahipAdSoyad { get; set; } = string.Empty;
    public int RandevuSayisi { get; set; }
    public int AsiSayisi { get; set; }
}

public class HayvanDetayViewModel : HayvanListeSatiri
{
    public string? SahipEposta { get; set; }
    public AsiTakvimiDto? Takvim { get; set; }
    public string? TakvimHatasi { get; set; }
}
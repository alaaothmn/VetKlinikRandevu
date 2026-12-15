using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class HizmetFormViewModel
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
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; } = 30;

    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Ücret 0 ile 100.000 arasında olmalıdır.")]
    [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = true)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;
}

public class HizmetListeSatiri
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public bool Aktif { get; set; }
    public int RandevuSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
}

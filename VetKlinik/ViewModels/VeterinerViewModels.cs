using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

// Kutucuklu seçim listeleri (hizmetler, uzmanlık alanları) için
public class SecimOgesi
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public bool Secili { get; set; }
}

public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon (isteğe bağlı)")]
    public string? Telefon { get; set; }

    [StringLength(1000, ErrorMessage = "Hakkında alanı en fazla 1000 karakter olabilir.")]
    [Display(Name = "Hakkında")]
    public string? Aciklama { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    // Yalnızca düzenleme ekranında gösterilir (değiştirilemez)
    public string? EpostaGoster { get; set; }

    public List<SecimOgesi> Hizmetler { get; set; } = new();
    public List<SecimOgesi> UzmanlikAlanlari { get; set; } = new();
}

public class VeterinerOlusturViewModel : VeterinerFormViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre Tekrar")]
    public string SifreTekrar { get; set; } = string.Empty;
}

public class VeterinerListeSatiri
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string? Eposta { get; set; }
    public string? Telefon { get; set; }
    public bool Aktif { get; set; }
    public List<string> UzmanlikAlanlari { get; set; } = new();
    public int HizmetSayisi { get; set; }
    public int MusaitlikSayisi { get; set; }
    public int RandevuSayisi { get; set; }
}
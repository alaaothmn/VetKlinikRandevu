using System.ComponentModel.DataAnnotations;
using VetKlinik.Dtos;

namespace VetKlinik.ViewModels;

// Tamamla ve Muayene Notu ekranlarının ortak formu
public class MuayeneNotuFormu
{
    public int Id { get; set; }

    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? Not { get; set; }

    // Yalnızca ekranda göstermek için, formdan alınmaz
    public RandevuDto? Randevu { get; set; }
}

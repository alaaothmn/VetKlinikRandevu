using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

public class ApiGirisDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Sifre { get; set; } = string.Empty;
}
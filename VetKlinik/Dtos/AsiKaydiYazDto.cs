using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

public class AsiKaydiYazDto
{
    // Güncellemede yok sayılır (kayıt başka bir hayvana taşınamaz)
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly YapildigiTarih { get; set; }

    public DateOnly? SonrakiDozTarihi { get; set; }
}

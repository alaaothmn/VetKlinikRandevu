using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

public class VeterinerApiDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public List<string> UzmanlikAlanlari { get; set; } = new();
    public List<string> Hizmetler { get; set; } = new();
}

public class TamamlaApiDto
{
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    public string? MuayeneNotu { get; set; }
}

public class MuayeneNotuApiDto
{
    [Required(ErrorMessage = "Muayene notu boş olamaz.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    public string Metin { get; set; } = string.Empty;
}

public class HizmetOzetiDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int ToplamRandevu { get; set; }
    public int TamamlananRandevu { get; set; }
    public decimal Ciro { get; set; }
}

public class HizmetOzetiRaporuDto
{
    public decimal ToplamCiro { get; set; }
    public List<HizmetOzetiDto> Hizmetler { get; set; } = new();
}

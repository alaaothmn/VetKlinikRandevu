namespace VetKlinik.Dtos;

public class AsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;

    // En yakın sonraki doz (yoksa null)
    public AsiKaydiDto? SiradakiAsi { get; set; }

    public List<AsiKaydiDto> Yaklasan { get; set; } = new();
    public List<AsiKaydiDto> Gecikmis { get; set; } = new();

    // Tüm aşı geçmişi, en yeniden eskiye
    public List<AsiKaydiDto> Gecmis { get; set; } = new();
}
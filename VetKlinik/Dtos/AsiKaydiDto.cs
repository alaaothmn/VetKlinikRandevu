namespace VetKlinik.Dtos;

public class AsiKaydiDto
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string AsiAdi { get; set; } = string.Empty;
    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }

    // Yapıldı, Yaklaşıyor veya Gecikmiş
    public string Durum { get; set; } = string.Empty;

    // Sonraki doza kalan gün (gecikmişse negatif)
    public int? KalanGun { get; set; }
}
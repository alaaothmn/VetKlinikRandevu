namespace VetKlinik.Dtos;

public class UygunVeterinerDto
{
    public int VeterinerId { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public List<string> UzmanlikAlanlari { get; set; } = new();

    // "HH:mm" biçiminde, randevu başlayabilecek uygun saatler
    public List<string> Saatler { get; set; } = new();
}

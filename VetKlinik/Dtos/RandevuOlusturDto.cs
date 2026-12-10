using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    public int VeterinerId { get; set; }

    public DateTime Baslangic { get; set; }
}

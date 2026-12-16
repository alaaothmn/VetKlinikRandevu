using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Dtos;

namespace VetKlinik.ViewModels;

public class RandevuAlViewModel
{
    public int? EvcilHayvanId { get; set; }
    public int? HizmetId { get; set; }
    public string? Tarih { get; set; }          // yyyy-MM-dd

    public List<SelectListItem> Hayvanlar { get; set; } = new();
    public List<SelectListItem> Hizmetler { get; set; } = new();

    public string MinTarih { get; set; } = string.Empty;
    public string MaxTarih { get; set; } = string.Empty;

    // null: henüz arama yapılmadı, boş liste: uygun saat yok
    public List<UygunVeterinerDto>? Uygunlar { get; set; }
    public string? Hata { get; set; }
}

// Saat butonuna basılınca gönderilen form
public class RandevuAlFormu
{
    public int EvcilHayvanId { get; set; }
    public int HizmetId { get; set; }
    public int VeterinerId { get; set; }
    public string? Tarih { get; set; }          // yyyy-MM-dd
    public string? Saat { get; set; }           // HH:mm
}
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.ViewModels;

public static class GunBilgisi
{
    // Hafta Pazartesi'den başlar
    public static readonly DayOfWeek[] Sirali =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string Adi(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };
}

public class AralikSatiri
{
    public int Id { get; set; }
    public string Baslangic { get; set; } = string.Empty;
    public string Bitis { get; set; } = string.Empty;
}

public class GunSatiri
{
    public DayOfWeek Gun { get; set; }
    public string GunAdi { get; set; } = string.Empty;
    public List<AralikSatiri> Araliklar { get; set; } = new();
}

public class MusaitlikEkleViewModel
{
    [Range(0, 6, ErrorMessage = "Gün seçiniz.")]
    [Display(Name = "Gün")]
    public int Gun { get; set; } = (int)DayOfWeek.Monday;

    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:HH\\:mm}", ApplyFormatInEditMode = true)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly BaslangicSaati { get; set; } = new TimeOnly(9, 0);

    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:HH\\:mm}", ApplyFormatInEditMode = true)]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly BitisSaati { get; set; } = new TimeOnly(17, 0);
}

public class MusaitlikSayfaViewModel
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public bool YoneticiMi { get; set; }
    public string KlinikSaatleri { get; set; } = string.Empty;
    public List<GunSatiri> Gunler { get; set; } = new();
    public List<SelectListItem> GunSecenekleri { get; set; } = new();
    public MusaitlikEkleViewModel Form { get; set; } = new();
}

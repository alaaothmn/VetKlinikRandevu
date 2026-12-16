using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class HomeViewModel
{
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = new();
}
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi.ViewModels;

public class RandevuForm
{
    public int? HayvanId { get; set; }
    public int? HizmetId { get; set; }
    public DateOnly? Tarih { get; set; }
    public DateOnly Bugun { get; set; }
    public List<SelectListItem> Hayvanlar { get; set; } = [];
    public List<SelectListItem> Hizmetler { get; set; } = [];
    public List<UygunSaatAraligi> Saatler { get; set; } = [];
    public Dictionary<int, string> Hekimler { get; set; } = [];
}

using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.ViewModels;

public class RandevuYonetim
{
    public RandevuDurumu? Durum { get; init; }
    public string? HekimHesabi { get; init; }
    public DateTime Simdi { get; init; }
    public required IReadOnlyList<Randevu> Kayitlar { get; init; }
}

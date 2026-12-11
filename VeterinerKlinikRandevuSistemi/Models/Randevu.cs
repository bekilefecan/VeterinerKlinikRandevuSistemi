using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinikRandevuSistemi.Models;

public enum RandevuDurumu { Bekliyor, Onayli, Reddedildi }

[Index(nameof(VeterinerId), nameof(Baslangic))]
public class Randevu
{
    public int Id { get; set; }
    public int HayvanId { get; set; }
    public Hayvan? Hayvan { get; set; }
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
}

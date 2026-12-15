using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinikRandevuSistemi.Models;

public enum RandevuDurumu
{
    Bekliyor = 0,
    [Display(Name = "Onaylı")]
    Onayli = 1,
    Reddedildi = 2,
    [Display(Name = "Tamamlandı")]
    Tamamlandi = 3,
    [Display(Name = "İptal edildi")]
    Iptal = 4
}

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

    public const int NotSiniri = 2000;
    [MaxLength(NotSiniri)]
    public string? MuayeneNotu { get; set; }

    public bool Duzenlenebilir(DateTime simdi) =>
        Baslangic > simdi && Durum is RandevuDurumu.Bekliyor or RandevuDurumu.Onayli;

    public bool Silinebilir(DateTime simdi) =>
        Durum == RandevuDurumu.Iptal || (Durum == RandevuDurumu.Bekliyor && Baslangic > simdi);
}

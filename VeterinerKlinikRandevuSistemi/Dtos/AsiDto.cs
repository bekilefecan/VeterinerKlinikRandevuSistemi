using System.ComponentModel.DataAnnotations;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Dtos;

public class AsiEkleDto
{
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    public string AsiAdi { get; init; } = "";

    [Required(ErrorMessage = "Aşı tarihi zorunludur.")]
    public DateOnly? YapilmaTarihi { get; init; }
    public DateOnly? SonrakiDozTarihi { get; init; }
}

public record AsiDto(int Id, string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi)
{
    public static AsiDto Kayittan(AsiKaydi kayit) => new(kayit.Id, kayit.AsiAdi,
        DateOnly.FromDateTime(kayit.YapilmaTarihi),
        kayit.SonrakiDozTarihi is DateTime tarih ? DateOnly.FromDateTime(tarih) : null);
}

public record DozDto(string AsiAdi, DateOnly Tarih, int KalanGun, string Durum);
public record AsiTakvimiDto(List<AsiDto> Gecmis, List<DozDto> BekleyenDozlar);

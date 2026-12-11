using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Services;

// İlk ve son başlangıç dahildir. Son başlangıçtan sonra da hizmetin tamamına zaman vardır.
public record UygunSaatAraligi(int VeterinerId, DateTime IlkBaslangic, DateTime SonBaslangic);
public record RandevuSonucu(Randevu? Kayit, string? Hata);

public interface IRandevuService
{
    Task<List<UygunSaatAraligi>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null);
    Task<RandevuSonucu> OlusturAsync(string sahipId, int hayvanId, int veterinerId, int hizmetId, DateTime baslangic);
}

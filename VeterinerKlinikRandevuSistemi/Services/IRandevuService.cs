using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Services;

// İlk ve son başlangıç dahildir. Son başlangıçtan sonra da hizmetin tamamına zaman vardır.
public record UygunSaatAraligi(int VeterinerId, DateTime IlkBaslangic, DateTime SonBaslangic);
public record RandevuSonucu(Randevu? Kayit, string? Hata);
public enum RandevuIslemi { Basarili, Bulunamadi, DurumDegisti, GecersizNot }

public interface IRandevuService
{
    Task<List<UygunSaatAraligi>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null);
    Task<RandevuSonucu> OlusturAsync(string sahipId, int hayvanId, int veterinerId, int hizmetId, DateTime baslangic);
    Task<RandevuIslemi> KararVerAsync(int id, string kullaniciId, bool admin, bool onay);
    Task<RandevuIslemi> MuayeneyiTamamlaAsync(int id, string kullaniciId, string? not);
    Task<RandevuIslemi> IptalEtAsync(int id, string sahipId);
    Task<List<UygunSaatAraligi>> RandevuIcinUygunSaatlerAsync(Randevu kayit, DateOnly tarih);
    Task<RandevuSonucu> ZamanDegistirAsync(int id, string sahipId, DateTime baslangic);
    Task<RandevuIslemi> SilAsync(int id, string sahipId);
}

using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi.ViewModels;

public record RandevuDuzenleme(Randevu Kayit, DateOnly Bugun, DateOnly Tarih, List<UygunSaatAraligi> Saatler);

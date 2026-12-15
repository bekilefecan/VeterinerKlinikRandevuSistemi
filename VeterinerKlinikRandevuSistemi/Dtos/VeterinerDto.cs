namespace VeterinerKlinikRandevuSistemi.Dtos;

public record VeterinerDto(int Id, string AdSoyad, int KlinikId, string KlinikAdi,
    List<string> Uzmanliklar, List<HekimHizmetiDto> Hizmetler);

public record HekimHizmetiDto(int Id, string Ad, int SureDakika, decimal Ucret);
public record BaslangicAraligiDto(TimeOnly IlkBaslangic, TimeOnly SonBaslangic);
public record UygunVeterinerDto(int Id, string AdSoyad, List<BaslangicAraligiDto> Saatler);

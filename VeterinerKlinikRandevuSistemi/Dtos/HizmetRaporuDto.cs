namespace VeterinerKlinikRandevuSistemi.Dtos;

public record HizmetRaporuDto(List<HizmetOzetiDto> Hizmetler)
{
    public int ToplamRandevu => Hizmetler.Sum(h => h.RandevuSayisi);
    public decimal ToplamCiro => Hizmetler.Sum(h => h.Ciro);
}

public record HizmetOzetiDto(string HizmetAdi, int RandevuSayisi, int Bekliyor,
    int Onayli, int Reddedildi, int Iptal, int Tamamlandi, decimal Ciro);

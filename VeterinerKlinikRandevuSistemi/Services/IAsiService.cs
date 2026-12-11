using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Services
{
    public enum AsiDurumu
    {
        Gecikmis,  // sonraki doz tarihi geçmiş
        Yaklasan,  // önümüzdeki 30 gün içinde
        Planli     // daha ileri bir tarihte
    }

    // Yapılması beklenen bir aşı dozu
    public record BekleyenDoz(
        int HayvanId,
        string HayvanAdi,
        string AsiAdi,
        DateTime SonDozTarihi,
        DateTime SonrakiDozTarihi,
        int KalanGun,       // negatifse o kadar gün gecikmiş
        AsiDurumu Durum);

    // Bir kural ihlali: hangi alan, ne mesaj (MVC'de ModelState'e, MCP'de hata metnine dönüşür)
    public record AlanHatasi(string Alan, string Mesaj);

    public record AsiEklemeSonucu(AsiKaydi? Kayit, List<AlanHatasi> Hatalar)
    {
        public bool Basarili => Kayit != null && Hatalar.Count == 0;
    }

    // Aşı kuralları tek yerde: MVC sayfaları, MCP araçları (ve ileride REST API) bu servisi kullanır.
    public interface IAsiService
    {
        // Kullanıcının bekleyen dozları (en acil olan en üstte).
        // hayvanId verilirse sadece o hayvan. Başkasının hayvanı için boş liste döner.
        Task<List<BekleyenDoz>> BekleyenDozlarAsync(string sahipId, int? hayvanId = null);

        // Hayvanın tüm aşı kayıtları (yeniden eskiye). Başkasının hayvanı için boş liste döner.
        Task<List<AsiKaydi>> GecmisAsync(string sahipId, int hayvanId);

        // Aşı kaydı kuralları (eklemede ve düzenlemede aynı kurallar)
        List<AlanHatasi> KurallariDenetle(Hayvan hayvan, string? asiAdi, DateTime yapilmaTarihi, DateTime? sonrakiDozTarihi);

        // Sahiplik + kural kontrolü yapıp kaydı ekler
        Task<AsiEklemeSonucu> EkleAsync(string sahipId, int hayvanId, string asiAdi,
                                        DateTime yapilmaTarihi, DateTime? sonrakiDozTarihi);
    }
}

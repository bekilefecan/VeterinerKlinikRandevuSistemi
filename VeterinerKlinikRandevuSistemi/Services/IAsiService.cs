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

    // Aşı takvimi kuralları tek yerde dursun: MVC sayfaları, ileride REST API ve
    // MCP aracı (asi_takvimi) aynı servisi kullanacak.
    public interface IAsiService
    {
        // Kullanıcının bekleyen dozları (en acil olan en üstte).
        // hayvanId verilirse sadece o hayvan. Başkasının hayvanı için boş liste döner.
        Task<List<BekleyenDoz>> BekleyenDozlarAsync(string sahipId, int? hayvanId = null);
    }
}

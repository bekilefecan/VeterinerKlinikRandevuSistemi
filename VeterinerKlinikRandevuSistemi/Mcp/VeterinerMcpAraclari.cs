using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi.Mcp
{
    // Yapay zekâ asistanının (MCP istemcisi) çağırabileceği araçlar.
    //
    // YETKİ: /mcp ucu McpAnahtari şemasıyla korunur (Program.cs). Her araç sadece anahtarın
    // sahibi olan kullanıcının verisini görür ve değiştirir; başka kullanıcının hayvanı "bulunamadı" olur.
    // İŞ KURALLARI: Aşı hesapları ve kuralları MVC sayfalarıyla aynı IAsiService'te.
    [McpServerToolType]
    public class VeterinerMcpAraclari(AppDbContext db, IAsiService asiService, IHttpContextAccessor http)
    {
        private const string TarihBicimi = "yyyy-MM-dd";
        private static readonly CultureInfo Tr = new("tr-TR");

        private string KullaniciId =>
            http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new McpException("Kimlik doğrulanamadı.");

        // ---------- ARAÇ 1: hayvanlarim ----------
        [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
        [Description("Kullanıcının kayıtlı evcil hayvanlarını listeler (ad, tür, ırk, doğum tarihi, yaş, kilo).")]
        public async Task<object> Hayvanlarim()
        {
            var hayvanlar = await db.Hayvanlar.AsNoTracking()
                .Where(h => h.SahipId == KullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            return new
            {
                hayvanSayisi = hayvanlar.Count,
                hayvanlar = hayvanlar.Select(h => new
                {
                    ad = h.Ad,
                    tur = h.Tur,
                    irk = h.Irk,
                    dogumTarihi = h.DogumTarihi.ToString(TarihBicimi),
                    yas = YasMetni(h.DogumTarihi),
                    kiloKg = h.Kilo
                })
            };
        }

        // ---------- ARAÇ 2: asi_takvimi ----------
        [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
        [Description("Bir evcil hayvanın geçmiş aşılarını ve yaklaşan / gecikmiş aşı dozlarını döner. " +
                     "Örnek soru: \"Pamuk'un bir sonraki aşısı ne zaman?\"")]
        public async Task<object> AsiTakvimi(
            [Description("Evcil hayvanın adı (ör. Pamuk). Büyük/küçük harf fark etmez.")] string hayvanAdi)
        {
            var hayvan = await HayvanBulAsync(hayvanAdi);
            var gecmis = await asiService.GecmisAsync(KullaniciId, hayvan.Id);
            var bekleyen = await asiService.BekleyenDozlarAsync(KullaniciId, hayvan.Id);

            return new
            {
                hayvan = hayvan.Ad,
                bugun = DateTime.Today.ToString(TarihBicimi),
                bekleyenDozlar = bekleyen.Select(d => new
                {
                    asi = d.AsiAdi,
                    sonrakiDozTarihi = d.SonrakiDozTarihi.ToString(TarihBicimi),
                    durum = d.Durum switch
                    {
                        AsiDurumu.Gecikmis => $"{-d.KalanGun} gün gecikti",
                        AsiDurumu.Yaklasan => d.KalanGun == 0 ? "bugün" : $"{d.KalanGun} gün kaldı",
                        _ => $"planlı ({d.KalanGun} gün sonra)"
                    }
                }),
                gecmisAsilar = gecmis.Select(a => new
                {
                    asi = a.AsiAdi,
                    yapilmaTarihi = a.YapilmaTarihi.ToString(TarihBicimi),
                    sonrakiDozTarihi = a.SonrakiDozTarihi?.ToString(TarihBicimi)
                })
            };
        }

        // ---------- ARAÇ 3: asi_kaydi_ekle (veri yazan araç) ----------
        [McpServerTool(Name = "asi_kaydi_ekle", Destructive = false, Idempotent = false)]
        [Description("Bir evcil hayvana yapılmış aşıyı kaydeder. Kurallar web sitesiyle aynıdır: " +
                     "tarih gelecekte veya doğumdan önce olamaz, sonraki doz yapıldığı tarihten sonra olmalıdır.")]
        public async Task<object> AsiKaydiEkle(
            [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi,
            [Description("Aşının adı (ör. Kuduz, Karma)")] string asiAdi,
            [Description("Aşının yapıldığı tarih, yyyy-MM-dd biçiminde")] string yapilmaTarihi,
            [Description("Varsa sonraki doz tarihi, yyyy-MM-dd biçiminde; tek dozluk aşıda boş bırakın")] string? sonrakiDozTarihi = null)
        {
            var hayvan = await HayvanBulAsync(hayvanAdi);
            var yapilma = TarihCevir(yapilmaTarihi, "yapilmaTarihi")!.Value;
            var sonraki = TarihCevir(sonrakiDozTarihi, "sonrakiDozTarihi");

            var sonuc = await asiService.EkleAsync(KullaniciId, hayvan.Id, asiAdi, yapilma, sonraki);
            if (!sonuc.Basarili)
                throw new McpException("Aşı kaydı eklenemedi: " + string.Join(" ", sonuc.Hatalar.Select(h => h.Mesaj)));

            return new
            {
                mesaj = $"{hayvan.Ad} için {sonuc.Kayit!.AsiAdi} aşısı kaydedildi.",
                hayvan = hayvan.Ad,
                asi = sonuc.Kayit.AsiAdi,
                yapilmaTarihi = sonuc.Kayit.YapilmaTarihi.ToString(TarihBicimi),
                sonrakiDozTarihi = sonuc.Kayit.SonrakiDozTarihi?.ToString(TarihBicimi)
            };
        }

        // ---------- YARDIMCILAR ----------

        // Ada göre sadece kullanıcının kendi hayvanları arasında arar (Türkçe büyük/küçük harf duyarsız).
        // Not: SQLite Türkçe İ/ı dönüşümünü bilmediği için karşılaştırma C# tarafında yapılır.
        private async Task<Hayvan> HayvanBulAsync(string hayvanAdi)
        {
            var aranan = (hayvanAdi ?? "").Trim();
            var hayvanlar = await db.Hayvanlar.AsNoTracking()
                .Where(h => h.SahipId == KullaniciId)
                .ToListAsync();

            var eslesenler = hayvanlar
                .Where(h => string.Compare(h.Ad.Trim(), aranan, Tr, CompareOptions.IgnoreCase) == 0)
                .ToList();

            return eslesenler.Count switch
            {
                1 => eslesenler[0],
                0 => throw new McpException(hayvanlar.Count == 0
                    ? "Kayıtlı hayvanınız yok."
                    : $"'{aranan}' adında bir hayvanınız yok. Hayvanlarınız: {string.Join(", ", hayvanlar.Select(h => h.Ad))}."),
                _ => throw new McpException($"'{aranan}' adında birden fazla hayvanınız var; web sitesinden işlem yapın.")
            };
        }

        private static DateTime? TarihCevir(string? deger, string alan)
        {
            if (string.IsNullOrWhiteSpace(deger))
            {
                if (alan == "yapilmaTarihi")
                    throw new McpException("yapilmaTarihi zorunludur (yyyy-MM-dd).");
                return null;
            }

            return DateTime.TryParseExact(deger.Trim(), TarihBicimi, CultureInfo.InvariantCulture,
                                          DateTimeStyles.None, out var tarih)
                ? tarih
                : throw new McpException($"{alan} geçersiz: '{deger}'. Beklenen biçim yyyy-MM-dd (ör. 2026-03-15).");
        }

        private static string YasMetni(DateTime dogum)
        {
            var bugun = DateTime.Today;
            var ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month - (bugun.Day < dogum.Day ? 1 : 0);
            return ay < 12 ? $"{Math.Max(ay, 0)} aylık" : $"{ay / 12} yaşında";
        }
    }
}

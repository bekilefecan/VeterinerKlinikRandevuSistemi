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
    // İŞ KURALLARI: Aşı kuralları IAsiService'te, müsaitlik ve çakışma kontrolü IRandevuService'te;
    // MVC sayfalarıyla aynı servisler kullanılır, kural burada tekrar yazılmaz.
    [McpServerToolType]
    public class VeterinerMcpAraclari(AppDbContext db, IAsiService asiService, IRandevuService randevuService, IHttpContextAccessor http)
    {
        private const string TarihBicimi = "yyyy-MM-dd";
        private const string SaatBicimi = "yyyy-MM-dd HH:mm";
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

        // ---------- ARAÇ 4: uygun_saatler ----------
        [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
        [Description("Bir hizmet için belirli bir gündeki uygun randevu saatlerini hekim hekim listeler. " +
                     "Her aralıkta ilkBaslangic ile sonBaslangic arasındaki (dakika hassasiyetinde) her saat seçilebilir. " +
                     "Sonuçtaki hizmetId ve veterinerId, randevu_olustur aracında kullanılır.")]
        public async Task<object> UygunSaatler(
            [Description("Hizmetin adı (ör. Muayene, Aşı). Büyük/küçük harf fark etmez.")] string hizmetAdi,
            [Description("Tarih, yyyy-MM-dd biçiminde")] string tarih,
            [Description("Aynı adlı hizmet birden fazla klinikte varsa klinik adı")] string? klinikAdi = null)
        {
            var hizmet = await HizmetBulAsync(hizmetAdi, klinikAdi);
            var gun = DateOnly.FromDateTime(TarihCevir(tarih, "tarih")!.Value);

            var araliklar = await randevuService.UygunSaatlerAsync(hizmet.Id, gun);
            var hekimIdleri = araliklar.Select(a => a.VeterinerId).Distinct().ToList();
            var adlar = (await db.Veterinerler.AsNoTracking()
                    .Where(v => hekimIdleri.Contains(v.Id))
                    .Select(v => new { v.Id, v.Kullanici!.Ad, v.Kullanici.Soyad })
                    .ToListAsync())
                .ToDictionary(v => v.Id, v => $"{v.Ad} {v.Soyad}");

            return new
            {
                hizmetId = hizmet.Id,
                hizmet = hizmet.Ad,
                klinik = hizmet.Klinik!.Ad,
                sureDakika = hizmet.SureDakika,
                ucretTl = hizmet.Ucret,
                tarih = gun.ToString(TarihBicimi),
                uygunHekimSayisi = hekimIdleri.Count,
                hekimler = araliklar.GroupBy(a => a.VeterinerId).Select(g => new
                {
                    veterinerId = g.Key,
                    veteriner = adlar.GetValueOrDefault(g.Key, "?"),
                    uygunAraliklar = g.Select(a => new
                    {
                        ilkBaslangic = a.IlkBaslangic.ToString(SaatBicimi),
                        sonBaslangic = a.SonBaslangic.ToString(SaatBicimi)
                    })
                }),
                not = hekimIdleri.Count == 0 ? "Bu gün için uygun hekim veya saat yok; başka bir gün deneyin." : null
            };
        }

        // ---------- ARAÇ 5: randevu_olustur (veri yazan araç) ----------
        [McpServerTool(Name = "randevu_olustur", Destructive = false, Idempotent = false)]
        [Description("Kullanıcının bir hayvanı için randevu oluşturur. Önce uygun_saatler ile uygun bir saat bulunmalıdır. " +
                     "Çakışma ve çalışma saati kuralları web sitesiyle aynıdır; randevu \"Bekliyor\" durumunda açılır.")]
        public async Task<object> RandevuOlustur(
            [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi,
            [Description("uygun_saatler sonucundaki hizmetId")] int hizmetId,
            [Description("uygun_saatler sonucundaki veterinerId")] int veterinerId,
            [Description("Randevu başlangıcı, yyyy-MM-dd HH:mm biçiminde (ör. 2026-12-14 10:30)")] string baslangic)
        {
            var hayvan = await HayvanBulAsync(hayvanAdi);
            if (!DateTime.TryParseExact((baslangic ?? "").Trim(), SaatBicimi, CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out var zaman))
                throw new McpException($"baslangic geçersiz: '{baslangic}'. Beklenen biçim yyyy-MM-dd HH:mm (ör. 2026-12-14 10:30).");

            // Sahip her zaman anahtardan gelir; araç parametresi değildir
            var sonuc = await randevuService.OlusturAsync(KullaniciId, hayvan.Id, veterinerId, hizmetId, zaman);
            if (sonuc.Kayit == null)
                throw new McpException("Randevu oluşturulamadı: " + sonuc.Hata);

            var r = sonuc.Kayit;
            return new
            {
                mesaj = $"{hayvan.Ad} için randevu oluşturuldu; hekim onayı bekleniyor.",
                randevuId = r.Id,
                hayvan = hayvan.Ad,
                baslangic = r.Baslangic.ToString(SaatBicimi),
                bitis = r.Bitis.ToString(SaatBicimi),
                sureDakika = r.SureDakika,
                ucretTl = r.Ucret,
                durum = r.Durum.ToString()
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

        // Hizmeti ada göre bulur (Türkçe büyük/küçük harf duyarsız); birden fazla klinikte varsa klinik adı ister.
        private async Task<Hizmet> HizmetBulAsync(string hizmetAdi, string? klinikAdi)
        {
            var aranan = (hizmetAdi ?? "").Trim();
            var hepsi = await db.Hizmetler.AsNoTracking().Include(h => h.Klinik).ToListAsync();

            bool Esit(string a, string? b) => string.Compare(a.Trim(), (b ?? "").Trim(), Tr, CompareOptions.IgnoreCase) == 0;
            var eslesenler = hepsi.Where(h => Esit(h.Ad, aranan) && (string.IsNullOrWhiteSpace(klinikAdi) || Esit(h.Klinik!.Ad, klinikAdi))).ToList();

            return eslesenler.Count switch
            {
                1 => eslesenler[0],
                0 => throw new McpException($"'{aranan}' adında bir hizmet bulunamadı. Hizmetler: {string.Join(", ", hepsi.Select(h => h.Ad).Distinct())}."),
                _ => throw new McpException($"'{aranan}' birden fazla klinikte var: {string.Join(", ", eslesenler.Select(h => h.Klinik!.Ad))}. klinikAdi belirtin.")
            };
        }

        private static DateTime? TarihCevir(string? deger, string alan)
        {
            if (string.IsNullOrWhiteSpace(deger))
            {
                if (alan is "yapilmaTarihi" or "tarih")
                    throw new McpException($"{alan} zorunludur (yyyy-MM-dd).");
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

using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Services
{
    public class AsiService(AppDbContext db) : IAsiService
    {
        public const int YaklasanGunSiniri = 30;

        // "Karma" ile "karma" aynı aşı sayılsın (Türkçe i/İ kurallarıyla)
        private static readonly StringComparer AsiAdiKarsilastirici =
            StringComparer.Create(new CultureInfo("tr-TR"), ignoreCase: true);

        public async Task<List<BekleyenDoz>> BekleyenDozlarAsync(string sahipId, int? hayvanId = null)
        {
            // Sahiplik süzgeci her zaman uygulanır
            var sorgu = db.AsiKayitlari.AsNoTracking()
                .Where(a => a.Hayvan!.SahipId == sahipId);

            if (hayvanId.HasValue)
                sorgu = sorgu.Where(a => a.HayvanId == hayvanId.Value);

            var kayitlar = await sorgu
                .Select(a => new
                {
                    a.Id,
                    a.HayvanId,
                    HayvanAdi = a.Hayvan!.Ad,
                    a.AsiAdi,
                    a.YapilmaTarihi,
                    a.SonrakiDozTarihi
                })
                .ToListAsync();

            var bugun = DateTime.Today;

            // Her hayvanın her aşısı için sadece EN SON yapılan doza bakılır.
            // Yeni doz girildiyse eski kaydın "sonraki doz" tarihi artık geçerli değildir.
            return kayitlar
                .GroupBy(k => k.HayvanId)
                .SelectMany(hayvan => hayvan
                    .GroupBy(k => k.AsiAdi.Trim(), AsiAdiKarsilastirici)
                    .Select(asi => asi.OrderByDescending(k => k.YapilmaTarihi)
                                      .ThenByDescending(k => k.Id)
                                      .First()))
                .Where(k => k.SonrakiDozTarihi.HasValue)
                .Select(k =>
                {
                    var sonraki = k.SonrakiDozTarihi!.Value.Date;
                    var kalan = (sonraki - bugun).Days;
                    var durum = kalan < 0 ? AsiDurumu.Gecikmis
                              : kalan <= YaklasanGunSiniri ? AsiDurumu.Yaklasan
                              : AsiDurumu.Planli;

                    return new BekleyenDoz(k.HayvanId, k.HayvanAdi, k.AsiAdi,
                        k.YapilmaTarihi, sonraki, kalan, durum);
                })
                .OrderBy(d => d.SonrakiDozTarihi)
                .ThenBy(d => d.HayvanAdi)
                .ToList();
        }

        public Task<List<AsiKaydi>> GecmisAsync(string sahipId, int hayvanId) =>
            db.AsiKayitlari.AsNoTracking()
                .Where(a => a.HayvanId == hayvanId && a.Hayvan!.SahipId == sahipId)
                .OrderByDescending(a => a.YapilmaTarihi).ThenByDescending(a => a.Id)
                .ToListAsync();

        public List<AlanHatasi> KurallariDenetle(Hayvan hayvan, string? asiAdi,
                                                 DateTime yapilmaTarihi, DateTime? sonrakiDozTarihi)
        {
            var hatalar = new List<AlanHatasi>();
            var ad = asiAdi?.Trim() ?? "";

            if (ad.Length < 2 || ad.Length > 100)
                hatalar.Add(new(nameof(AsiKaydi.AsiAdi), "Aşı adı 2-100 karakter olmalıdır."));

            if (yapilmaTarihi.Date > DateTime.Today)
                hatalar.Add(new(nameof(AsiKaydi.YapilmaTarihi), "Yapıldığı tarih gelecekte olamaz."));

            if (yapilmaTarihi.Date < hayvan.DogumTarihi.Date)
                hatalar.Add(new(nameof(AsiKaydi.YapilmaTarihi), "Aşı tarihi hayvanın doğum tarihinden önce olamaz."));

            if (sonrakiDozTarihi.HasValue && sonrakiDozTarihi.Value.Date <= yapilmaTarihi.Date)
                hatalar.Add(new(nameof(AsiKaydi.SonrakiDozTarihi), "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır."));

            return hatalar;
        }

        public async Task<AsiEklemeSonucu> EkleAsync(string sahipId, int hayvanId, string asiAdi,
                                                     DateTime yapilmaTarihi, DateTime? sonrakiDozTarihi)
        {
            // Sahiplik: hayvan bu kullanıcıya ait değilse "bulunamadı" (başkasının kaydı sızdırılmaz)
            var hayvan = await db.Hayvanlar.FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == sahipId);
            if (hayvan == null)
                return new(null, [new("HayvanId", "Hayvan bulunamadı.")]);

            var hatalar = KurallariDenetle(hayvan, asiAdi, yapilmaTarihi, sonrakiDozTarihi);
            if (hatalar.Count > 0)
                return new(null, hatalar);

            var kayit = new AsiKaydi
            {
                HayvanId = hayvan.Id,
                AsiAdi = asiAdi.Trim(),
                YapilmaTarihi = yapilmaTarihi.Date,
                SonrakiDozTarihi = sonrakiDozTarihi?.Date
            };
            db.AsiKayitlari.Add(kayit);
            await db.SaveChangesAsync();
            return new(kayit, []);
        }
    }
}

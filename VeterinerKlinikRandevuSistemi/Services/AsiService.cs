using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;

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
    }
}

using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Dtos;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Services;

public class RaporService(AppDbContext db)
{
    public async Task<HizmetRaporuDto> HizmetRaporuAsync(DateOnly? baslangic = null,
        DateOnly? bitis = null, int? klinikId = null, CancellationToken cancellationToken = default)
    {
        var randevular = db.Randevular.AsNoTracking();
        if (klinikId.HasValue)
            randevular = randevular.Where(r => r.Hizmet!.KlinikId == klinikId);
        if (baslangic.HasValue)
        {
            var ilkGun = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            randevular = randevular.Where(r => r.Baslangic >= ilkGun);
        }
        if (bitis.HasValue && bitis.Value < DateOnly.MaxValue)
        {
            var ertesiGun = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            randevular = randevular.Where(r => r.Baslangic < ertesiGun);
        }

        // Aynı adlı hizmetler klinikler arasında tek satırda gösterilir.
        // Tarife değişse bile ciro için randevu alınırken kaydedilen ücret geçerlidir.
        var hizmetler = await randevular
            .GroupBy(r => r.Hizmet!.Ad)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
            .Select(g => new HizmetOzetiDto(g.Key, g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                g.Count(r => r.Durum == RandevuDurumu.Onayli),
                g.Count(r => r.Durum == RandevuDurumu.Reddedildi),
                g.Count(r => r.Durum == RandevuDurumu.Iptal),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m)))
            .ToListAsync(cancellationToken);

        return new HizmetRaporuDto(hizmetler);
    }
}

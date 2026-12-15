using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Services;

public class RandevuService(AppDbContext db, TimeProvider saat) : IRandevuService
{
    public Task<List<UygunSaatAraligi>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null) =>
        UygunSaatleriBulAsync(hizmetId, tarih, veterinerId);

    public Task<List<UygunSaatAraligi>> RandevuIcinUygunSaatlerAsync(Randevu kayit, DateOnly tarih) =>
        UygunSaatleriBulAsync(kayit.HizmetId, tarih, kayit.VeterinerId, kayit.Id, kayit.SureDakika);

    private async Task<List<UygunSaatAraligi>> UygunSaatleriBulAsync(int hizmetId, DateOnly tarih,
        int? veterinerId, int? haricRandevuId = null, int? kayitliSure = null)
    {
        var simdi = saat.GetLocalNow().DateTime;
        var hizmet = await db.Hizmetler.AsNoTracking().Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);
        var sure = kayitliSure ?? hizmet?.SureDakika ?? 0;
        if (hizmet == null || tarih < DateOnly.FromDateTime(simdi) || sure is <= 0 or >= 1440)
            return [];

        var mesailer = await db.Musaitlikler.AsNoTracking()
            .Where(m => m.Gun == tarih.DayOfWeek && (!veterinerId.HasValue || m.VeterinerId == veterinerId)
                && m.Veteriner!.KlinikId == hizmet.KlinikId
                && m.Veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            .OrderBy(m => m.VeterinerId).ThenBy(m => m.BaslangicSaati).ToListAsync();
        var hekimler = mesailer.Select(m => m.VeterinerId).Distinct().ToArray();
        if (hekimler.Length == 0) return [];

        var acilis = tarih.ToDateTime(hizmet.Klinik!.AcilisSaati);
        var kapanis = tarih.ToDateTime(hizmet.Klinik.KapanisSaati);
        var dolu = (await db.Randevular.AsNoTracking()
            .Where(r => r.Id != haricRandevuId && hekimler.Contains(r.VeterinerId) && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.Iptal
                && r.Baslangic < kapanis && r.Bitis > acilis)
            .OrderBy(r => r.Baslangic).Select(r => new { r.VeterinerId, r.Baslangic, r.Bitis }).ToListAsync())
            .ToLookup(r => r.VeterinerId);
        var sonuc = new List<UygunSaatAraligi>();
        foreach (var hekim in mesailer.GroupBy(m => m.VeterinerId))
        {
            var vardiyalar = new List<(DateTime Bas, DateTime Son)>();
            foreach (var m in hekim)
            {
                var bas = tarih.ToDateTime(m.BaslangicSaati);
                var son = tarih.ToDateTime(m.BitisSaati);
                if (bas < acilis) bas = acilis;
                if (bas <= simdi) bas = simdi.AddTicks(1);
                if (son > kapanis) son = kapanis;
                if (bas >= son) continue;
                if (vardiyalar.Count == 0 || vardiyalar[^1].Son < bas)
                    vardiyalar.Add((bas, son));
                else if (son > vardiyalar[^1].Son)
                    vardiyalar[^1] = (vardiyalar[^1].Bas, son);
            }

            foreach (var vardiya in vardiyalar)
            {
                var bas = vardiya.Bas;
                foreach (var r in dolu[hekim.Key])
                {
                    if (r.Bitis <= bas) continue;
                    if (r.Baslangic >= vardiya.Son) break;
                    AralikEkle(bas, r.Baslangic);
                    bas = r.Bitis;
                }
                AralikEkle(bas, vardiya.Son);
            }

            void AralikEkle(DateTime bas, DateTime son)
            {
                var dakika = TimeSpan.TicksPerMinute;
                if ((son - bas).TotalMinutes < sure) return;
                var ilk = bas.AddTicks((dakika - bas.Ticks % dakika) % dakika);
                var sonBaslangic = son.AddMinutes(-sure);
                var sonDakika = sonBaslangic.AddTicks(-(sonBaslangic.Ticks % dakika));
                if (ilk <= sonDakika) sonuc.Add(new(hekim.Key, ilk, sonDakika));
            }
        }
        return sonuc;
    }

    public async Task<RandevuSonucu> OlusturAsync(string sahipId, int hayvanId, int veterinerId, int hizmetId, DateTime baslangic)
    {
        if (baslangic <= saat.GetLocalNow().DateTime || baslangic.Ticks % TimeSpan.TicksPerMinute != 0)
            return new(null, "Gelecekte, dakika hassasiyetinde bir saat seçin.");

        // SQLite yazma işlemi baştan kilit alır. İkinci istek, ilk kaydı gördükten sonra uygunluğu kontrol eder.
        using var tx = await db.Database.BeginTransactionAsync();
        if (!await db.Hayvanlar.AnyAsync(h => h.Id == hayvanId && h.SahipId == sahipId))
            return new(null, "Seçilen hayvan hesabınızda bulunamadı.");
        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null || !await db.VeterinerHizmetler.AnyAsync(vh => vh.VeterinerId == veterinerId
            && vh.HizmetId == hizmetId && vh.Veteriner!.KlinikId == hizmet.KlinikId))
            return new(null, "Seçilen hekim bu hizmeti vermiyor.");
        var araliklar = await UygunSaatlerAsync(hizmetId, DateOnly.FromDateTime(baslangic), veterinerId);
        if (!araliklar.Any(a => a.IlkBaslangic <= baslangic && baslangic <= a.SonBaslangic))
        {
            if (hizmet.SureDakika is > 0 and < 1440 && DateTime.MaxValue - baslangic >= TimeSpan.FromMinutes(hizmet.SureDakika))
            {
                var bitis = baslangic.AddMinutes(hizmet.SureDakika);
                if (await db.Randevular.AnyAsync(r => r.VeterinerId == veterinerId && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.Iptal
                    && r.Baslangic < bitis && baslangic < r.Bitis))
                    return new(null, "Seçilen saat ve hizmet süresi hekimin başka bir randevusuyla çakışıyor.");
            }
            return new(null, "Hizmetin tamamı hekimin ve kliniğin çalışma saatleri içinde olmalıdır.");
        }

        var kayit = new Randevu {
            HayvanId = hayvanId, VeterinerId = veterinerId, HizmetId = hizmet.Id,
            Baslangic = baslangic, Bitis = baslangic.AddMinutes(hizmet.SureDakika),
            SureDakika = hizmet.SureDakika, Ucret = hizmet.Ucret
        };
        db.Randevular.Add(kayit);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(kayit, null);
    }

    public async Task<RandevuSonucu> ZamanDegistirAsync(int id, string sahipId, DateTime baslangic)
    {
        // Oluşturma ile aynı yazma kilidi altında uygunluğu tekrar kontrol et.
        using var tx = await db.Database.BeginTransactionAsync();
        var kayit = await db.Randevular.SingleOrDefaultAsync(r => r.Id == id && r.Hayvan!.SahipId == sahipId);
        if (kayit == null) return new(null, "Randevu bulunamadı.");
        var simdi = saat.GetLocalNow().DateTime;
        if (!kayit.Duzenlenebilir(simdi))
            return new(null, "Yalnızca başlamamış bekleyen veya onaylı randevular düzenlenebilir.");
        if (baslangic == kayit.Baslangic) return new(kayit, null);
        if (baslangic <= simdi || baslangic.Ticks % TimeSpan.TicksPerMinute != 0)
            return new(null, "Gelecekte, dakika hassasiyetinde bir saat seçin.");

        var araliklar = await RandevuIcinUygunSaatlerAsync(kayit, DateOnly.FromDateTime(baslangic));
        if (!araliklar.Any(a => a.IlkBaslangic <= baslangic && baslangic <= a.SonBaslangic))
            return new(null, "Seçilen saat hizmet süresi boyunca uygun değil. Lütfen başka bir saat seçin.");

        kayit.Baslangic = baslangic;
        kayit.Bitis = baslangic.AddMinutes(kayit.SureDakika);
        kayit.Durum = RandevuDurumu.Bekliyor;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(kayit, null);
    }

    public async Task<RandevuIslemi> SilAsync(int id, string sahipId)
    {
        var simdi = saat.GetLocalNow().DateTime;
        var kayit = db.Randevular.Where(r => r.Id == id && r.Hayvan!.SahipId == sahipId);
        var silinen = await kayit.Where(r => r.Durum == RandevuDurumu.Iptal
            || (r.Durum == RandevuDurumu.Bekliyor && r.Baslangic > simdi)).ExecuteDeleteAsync();
        if (silinen == 1) return RandevuIslemi.Basarili;
        return await kayit.AnyAsync() ? RandevuIslemi.DurumDegisti : RandevuIslemi.Bulunamadi;
    }

    public async Task<RandevuIslemi> KararVerAsync(int id, string kullaniciId, bool admin, bool onay)
    {
        var kayit = db.Randevular.Where(r => r.Id == id && (admin || r.Veteriner!.KullaniciId == kullaniciId));
        var durum = onay ? RandevuDurumu.Onayli : RandevuDurumu.Reddedildi;

        // İki kişi aynı anda karar verirse yalnızca ilk işlem bekleyen kaydı değiştirir.
        var sayi = await kayit.Where(r => r.Durum == RandevuDurumu.Bekliyor)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Durum, durum));
        if (sayi == 1) return RandevuIslemi.Basarili;
        return await kayit.AnyAsync() ? RandevuIslemi.DurumDegisti : RandevuIslemi.Bulunamadi;
    }

    public async Task<RandevuIslemi> MuayeneyiTamamlaAsync(int id, string kullaniciId, string? not)
    {
        if (string.IsNullOrWhiteSpace(not) || not.Length > Randevu.NotSiniri)
            return RandevuIslemi.GecersizNot;

        var kayit = db.Randevular.Where(r => r.Id == id && r.Veteriner!.KullaniciId == kullaniciId);
        var simdi = saat.GetLocalNow().DateTime;
        var sayi = await kayit.Where(r => r.Durum == RandevuDurumu.Onayli && r.Bitis <= simdi)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.MuayeneNotu, not.Trim())
                .SetProperty(r => r.Durum, RandevuDurumu.Tamamlandi));
        if (sayi == 1) return RandevuIslemi.Basarili;
        return await kayit.AnyAsync() ? RandevuIslemi.DurumDegisti : RandevuIslemi.Bulunamadi;
    }

    // Üye yalnızca kendi hayvanının, henüz başlamamış ve bekleyen/onaylı randevusunu iptal edebilir.
    // Tek UPDATE ile yapılır: aynı anda gelen karar/iptal istekleri birbirini ezmez.
    public async Task<RandevuIslemi> IptalEtAsync(int id, string sahipId)
    {
        var kayit = db.Randevular.Where(r => r.Id == id && r.Hayvan!.SahipId == sahipId);
        var simdi = saat.GetLocalNow().DateTime;
        var sayi = await kayit
            .Where(r => (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onayli) && r.Baslangic > simdi)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Durum, RandevuDurumu.Iptal));
        if (sayi == 1) return RandevuIslemi.Basarili;
        return await kayit.AnyAsync() ? RandevuIslemi.DurumDegisti : RandevuIslemi.Bulunamadi;
    }
}

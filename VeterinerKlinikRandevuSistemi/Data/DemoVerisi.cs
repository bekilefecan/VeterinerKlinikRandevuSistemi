using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Data;

internal static class DemoVerisi
{
    // Bu giriş bilgileri yalnızca yerel sunum için oluşturulan .test hesaplarına aittir.
    private const string DemoSifre = "PatiDemo123!";

    public static async Task OlusturAsync(AppDbContext db, UserManager<ApplicationUser> users,
        string adminId, TimeProvider saat)
    {
        // Hesaplar ve örnek kayıtlar birlikte kaydedilir. Dolu veritabanına dokunulmaz.
        await using var islem = await db.Database.BeginTransactionAsync();
        if (await db.Users.AnyAsync(u => u.Id != adminId) || await db.Klinikler.AnyAsync())
            return;

        var uye = await HesapOlusturAsync(users, "Deniz", "Demo", "uye@patirota.test", Roller.Uye);
        var hekimHesabi = await HesapOlusturAsync(users, "Ekin", "Demo", "veteriner@patirota.test", Roller.Veteriner);
        var bugun = saat.GetLocalNow().Date;

        var klinik = new Klinik
        {
            Ad = "PatiRota Demo Kliniği",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(17, 0)
        };
        var muayene = new Hizmet { Ad = "Genel muayene", Klinik = klinik, SureDakika = 30, Ucret = 350m };
        var asi = new Hizmet { Ad = "Aşı uygulaması", Klinik = klinik, SureDakika = 20, Ucret = 250m };
        var hekim = new Veteriner
        {
            KullaniciId = hekimHesabi.Id,
            Klinik = klinik,
            Uzmanliklar = { new Uzmanlik { Ad = "Küçük hayvan sağlığı" } },
            VeterinerHizmetler =
            {
                new VeterinerHizmet { Hizmet = muayene },
                new VeterinerHizmet { Hizmet = asi }
            }
        };
        foreach (var gun in Enum.GetValues<DayOfWeek>())
        {
            hekim.Musaitlikler.Add(new Musaitlik
            {
                Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(17, 0)
            });
        }

        var pamuk = new Hayvan
        {
            Ad = "Pamuk", Tur = "Kedi", Irk = "Tekir", SahipId = uye.Id,
            DogumTarihi = bugun.AddYears(-3), Kilo = 4.2
        };
        var boncuk = new Hayvan
        {
            Ad = "Boncuk", Tur = "Köpek", Irk = "Melez", SahipId = uye.Id,
            DogumTarihi = bugun.AddYears(-2), Kilo = 12.5
        };
        db.AsiKayitlari.AddRange(
            new AsiKaydi { Hayvan = pamuk, AsiAdi = "Karma", YapilmaTarihi = bugun.AddDays(-20), SonrakiDozTarihi = bugun.AddDays(7) },
            new AsiKaydi { Hayvan = boncuk, AsiAdi = "Kuduz", YapilmaTarihi = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddDays(25) });
        db.Randevular.AddRange(
            OrnekRandevu(pamuk, hekim, muayene, bugun.AddDays(-2).AddHours(10), RandevuDurumu.Tamamlandi,
                "Genel durumu iyi. Bir sonraki kontrolde aşı takvimi gözden geçirilecek."),
            OrnekRandevu(boncuk, hekim, muayene, bugun.AddDays(-1).AddHours(11), RandevuDurumu.Onayli),
            OrnekRandevu(pamuk, hekim, asi, bugun.AddDays(1).AddHours(10), RandevuDurumu.Bekliyor),
            OrnekRandevu(boncuk, hekim, muayene, bugun.AddDays(2).AddHours(14), RandevuDurumu.Onayli));
        await db.SaveChangesAsync();
        await islem.CommitAsync();
    }

    private static async Task<ApplicationUser> HesapOlusturAsync(UserManager<ApplicationUser> users,
        string ad, string soyad, string eposta, string rol)
    {
        var hesap = new ApplicationUser { Ad = ad, Soyad = soyad, Email = eposta, UserName = eposta, EmailConfirmed = true };
        BasariliOlmali(await users.CreateAsync(hesap, DemoSifre));
        BasariliOlmali(await users.AddToRoleAsync(hesap, rol));
        return hesap;
    }

    private static void BasariliOlmali(IdentityResult sonuc)
    {
        if (!sonuc.Succeeded)
            throw new InvalidOperationException("Demo hesabı hazırlanamadı. "
                + string.Join(" ", sonuc.Errors.Select(e => e.Description)));
    }

    private static Randevu OrnekRandevu(Hayvan hayvan, Veteriner hekim, Hizmet hizmet,
        DateTime baslangic, RandevuDurumu durum, string? not = null) => new()
    {
        Hayvan = hayvan, Veteriner = hekim, Hizmet = hizmet,
        Baslangic = baslangic, Bitis = baslangic.AddMinutes(hizmet.SureDakika),
        SureDakika = hizmet.SureDakika, Ucret = hizmet.Ucret, Durum = durum, MuayeneNotu = not
    };
}

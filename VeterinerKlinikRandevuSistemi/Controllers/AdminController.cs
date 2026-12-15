using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.Services;
using VeterinerKlinikRandevuSistemi.ViewModels;

namespace VeterinerKlinikRandevuSistemi.Controllers;

// Yönetim paneli: özet sayılar ve kullanıcı yönetimi. Sadece Admin.
//
// ROL KURALI: Bu panelden sadece "Admin" yetkisi verilip alınır.
// "Veteriner" rolü, Veterinerler sayfasında profil oluşturulunca verilir ve profil silinince alınır;
// burada değiştirilirse rol ile profil birbirini tutmaz. "Uye" rolü kayıtta otomatik gelir.
[Authorize(Roles = Roller.Admin)]
[AutoValidateAntiforgeryToken]
public class AdminController(AppDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    private string KullaniciId => userManager.GetUserId(User)!;

    // ---------- DASHBOARD ----------
    public async Task<IActionResult> Index([FromServices] RaporService rapor)
    {
        // Not: SQLite, DateTimeOffset karşılaştırmasını SQL'e çeviremez. Bu yüzden kilit bitiş
        // tarihlerini çekip karşılaştırmayı C# tarafında yapıyoruz (kilitli hesap sayısı az olur).
        var kilitBitisleri = await db.Users.Where(u => u.LockoutEnd != null)
            .Select(u => u.LockoutEnd).ToListAsync();

        var model = new AdminOzetViewModel
        {
            UyeSayisi = await RoldekiKullaniciSayisi(Roller.Uye),
            VeterinerSayisi = await RoldekiKullaniciSayisi(Roller.Veteriner),
            AdminSayisi = await RoldekiKullaniciSayisi(Roller.Admin),
            KilitliHesapSayisi = kilitBitisleri.Count(KilitliMi),

            KlinikSayisi = await db.Klinikler.CountAsync(),
            HizmetSayisi = await db.Hizmetler.CountAsync(),
            HayvanSayisi = await db.Hayvanlar.CountAsync(),
            AsiKaydiSayisi = await db.AsiKayitlari.CountAsync(),
            HizmetRaporu = await rapor.HizmetRaporuAsync(cancellationToken: HttpContext.RequestAborted)
        };

        // LINQ ile gruplama: her türden kaç hayvan var (SQL'de GROUP BY olarak çalışır)
        var turler = await db.Hayvanlar
            .GroupBy(h => h.Tur)
            .Select(g => new { Tur = g.Key, Sayi = g.Count() })
            .OrderByDescending(t => t.Sayi).ThenBy(t => t.Tur)
            .ToListAsync();
        model.TurDagilimi = turler.Select(t => new TurSayisi(t.Tur, t.Sayi)).ToList();

        return View(model);
    }

    // ---------- KULLANICI LİSTESİ ----------  /Admin/Kullanicilar?arama=ali&rol=Uye
    public async Task<IActionResult> Kullanicilar(string? arama, string? rol)
    {
        var sorgu = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            sorgu = sorgu.Where(u => u.Ad.Contains(a) || u.Soyad.Contains(a) || u.Email!.Contains(a));
        }

        if (!string.IsNullOrEmpty(rol) && Roller.Hepsi.Contains(rol))
        {
            sorgu = sorgu.Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id &&
                db.Roles.Any(r => r.Id == ur.RoleId && r.Name == rol)));
        }
        else
        {
            rol = null;
        }

        var kullanicilar = await sorgu
            .OrderBy(u => u.Ad).ThenBy(u => u.Soyad).ThenBy(u => u.Email)
            .Select(u => new KullaniciSatiri
            {
                Id = u.Id,
                AdSoyad = u.Ad + " " + u.Soyad,
                Email = u.Email!,
                Telefon = u.PhoneNumber,
                HayvanSayisi = u.Hayvanlar.Count,
                KilitBitisi = u.LockoutEnd,
                Roller = db.UserRoles.Where(ur => ur.UserId == u.Id)
                    .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                    .ToList()
            })
            .ToListAsync();

        foreach (var k in kullanicilar)
        {
            k.KendisiMi = k.Id == KullaniciId;
            k.Kilitli = KilitliMi(k.KilitBitisi);
        }

        return View(new KullaniciListesiViewModel { Arama = arama, Rol = rol, Kullanicilar = kullanicilar });
    }

    // ---------- ADMIN YETKİSİ ----------

    [HttpPost]
    public async Task<IActionResult> AdminYap(string id)
    {
        var kullanici = await userManager.FindByIdAsync(id);
        if (kullanici == null)
            return NotFound();

        if (!await userManager.IsInRoleAsync(kullanici, Roller.Admin))
        {
            await userManager.AddToRoleAsync(kullanici, Roller.Admin);
            await userManager.UpdateSecurityStampAsync(kullanici); // açık oturumu yenilensin
            TempData["Mesaj"] = $"{kullanici.Ad} {kullanici.Soyad} artık Admin.";
        }

        return KullanicilaraDon();
    }

    [HttpPost]
    public async Task<IActionResult> AdminligiKaldir(string id)
    {
        var kullanici = await userManager.FindByIdAsync(id);
        if (kullanici == null)
            return NotFound();

        // Admin kendi yetkisini alamaz (paneli kilitleyip dışarıda kalmasın)
        if (kullanici.Id == KullaniciId)
            return HataIleDon("Kendi Admin yetkinizi kaldıramazsınız.");

        if (await userManager.IsInRoleAsync(kullanici, Roller.Admin))
        {
            if ((await userManager.GetUsersInRoleAsync(Roller.Admin)).Count <= 1)
                return HataIleDon("Sistemde en az bir Admin kalmalıdır.");

            await userManager.RemoveFromRoleAsync(kullanici, Roller.Admin);
            await userManager.UpdateSecurityStampAsync(kullanici);
            TempData["Mesaj"] = $"{kullanici.Ad} {kullanici.Soyad} kullanıcısının Admin yetkisi kaldırıldı.";
        }

        return KullanicilaraDon();
    }

    // ---------- HESAP KİLİTLEME ----------
    // Silmek yerine kilitliyoruz: hayvan, aşı ve (ileride) randevu geçmişi kaybolmaz.

    [HttpPost]
    public async Task<IActionResult> Kilitle(string id)
    {
        var kullanici = await userManager.FindByIdAsync(id);
        if (kullanici == null)
            return NotFound();

        if (kullanici.Id == KullaniciId)
            return HataIleDon("Kendi hesabınızı kilitleyemezsiniz.");

        await userManager.SetLockoutEnabledAsync(kullanici, true);
        await userManager.SetLockoutEndDateAsync(kullanici, DateTimeOffset.MaxValue);
        // Güvenlik damgası değişince kullanıcının açık oturumu da sonlanır
        await userManager.UpdateSecurityStampAsync(kullanici);

        TempData["Mesaj"] = $"{kullanici.Email} hesabı kilitlendi.";
        return KullanicilaraDon();
    }

    [HttpPost]
    public async Task<IActionResult> KilidiAc(string id)
    {
        var kullanici = await userManager.FindByIdAsync(id);
        if (kullanici == null)
            return NotFound();

        await userManager.SetLockoutEndDateAsync(kullanici, null);
        await userManager.ResetAccessFailedCountAsync(kullanici);

        TempData["Mesaj"] = $"{kullanici.Email} hesabının kilidi açıldı.";
        return KullanicilaraDon();
    }

    // ---------- YARDIMCILAR ----------

    private static bool KilitliMi(DateTimeOffset? kilitBitisi) =>
        kilitBitisi.HasValue && kilitBitisi.Value > DateTimeOffset.UtcNow;

    private Task<int> RoldekiKullaniciSayisi(string rol) =>
        db.UserRoles.CountAsync(ur => db.Roles.Any(r => r.Id == ur.RoleId && r.Name == rol));

    private IActionResult HataIleDon(string mesaj)
    {
        TempData["Hata"] = mesaj;
        return KullanicilaraDon();
    }

    // İşlemden sonra kullanıcıyı aynı arama/süzgeçle listeye geri götür (sadece site içi adres)
    private IActionResult KullanicilaraDon()
    {
        var donus = Request.Form["donus"].ToString();
        return !string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus)
            ? LocalRedirect(donus)
            : RedirectToAction(nameof(Kullanicilar));
    }
}

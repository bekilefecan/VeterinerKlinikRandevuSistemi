using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.Services;
using VeterinerKlinikRandevuSistemi.ViewModels;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public class RandevuController(AppDbContext db, UserManager<ApplicationUser> users,
    IRandevuService servis, TimeProvider saat) : Controller
{
    private const string Yetkililer = Roller.Admin + "," + Roller.Veteriner;
    private string KullaniciId => users.GetUserId(User)!;

    private IQueryable<Randevu> Randevular => db.Randevular.AsNoTracking()
        .Include(r => r.Hayvan)
        .Include(r => r.Hizmet).ThenInclude(h => h!.Klinik)
        .Include(r => r.Veteriner).ThenInclude(v => v!.Kullanici);

    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Index() => View(await Randevular
        .Where(r => r.Hayvan!.SahipId == KullaniciId)
        .OrderByDescending(r => r.Baslangic).ToListAsync());

    [Authorize(Roles = Roller.Uye)]
    [HttpGet]
    public async Task<IActionResult> Al(int? hayvanId, int? hizmetId, DateOnly? tarih)
    {
        var bugun = DateOnly.FromDateTime(saat.GetLocalNow().DateTime);
        var form = new RandevuForm {
            Bugun = bugun, Tarih = tarih ?? bugun, HayvanId = hayvanId, HizmetId = hizmetId,
            Hayvanlar = await db.Hayvanlar.Where(h => h.SahipId == KullaniciId).OrderBy(h => h.Ad)
                .Select(h => new SelectListItem(h.Ad + " (" + h.Tur + ")", h.Id.ToString())).ToListAsync()
        };
        var hizmetler = await db.Hizmetler.OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad, Klinik = h.Klinik!.Ad, h.SureDakika, h.Ucret }).ToListAsync();
        form.Hizmetler = hizmetler.Select(h => new SelectListItem(
            $"{h.Klinik} · {h.Ad} · {h.SureDakika} dk · {h.Ucret:N2} TL", h.Id.ToString())).ToList();

        if (hayvanId.HasValue && !form.Hayvanlar.Any(h => h.Value == hayvanId.ToString()))
            return NotFound();
        if (!hizmetId.HasValue || !hayvanId.HasValue) return View(form);
        if (!hizmetler.Any(h => h.Id == hizmetId)) return NotFound();
        if (tarih == null || tarih < bugun)
            ModelState.AddModelError("", "Bugünü veya ileri bir tarihi seçin.");
        if (!ModelState.IsValid) return View(form);

        form.Saatler = await servis.UygunSaatlerAsync(hizmetId.Value, tarih!.Value);
        var ids = form.Saatler.Select(s => s.VeterinerId).Distinct().ToArray();
        form.Hekimler = await db.Veterinerler.Where(v => ids.Contains(v.Id))
            .Select(v => new { v.Id, AdSoyad = v.Kullanici!.Ad + " " + v.Kullanici.Soyad })
            .ToDictionaryAsync(v => v.Id, v => v.AdSoyad);
        form.Saatler.RemoveAll(s => !form.Hekimler.ContainsKey(s.VeterinerId));
        return View(form);
    }

    [Authorize(Roles = Roller.Uye)]
    [HttpPost]
    public async Task<IActionResult> Al(int hayvanId, int hizmetId, DateOnly tarih, int veterinerId, TimeOnly? baslangic)
    {
        if (ModelState.IsValid && baslangic.HasValue)
        {
            var sonuc = await servis.OlusturAsync(KullaniciId, hayvanId, veterinerId, hizmetId, tarih.ToDateTime(baslangic.Value));
            if (sonuc.Kayit != null)
            {
                TempData["Mesaj"] = "Randevunuz oluşturuldu ve onay bekliyor.";
                return RedirectToAction(nameof(Index));
            }
            TempData["RandevuHatasi"] = sonuc.Hata;
        }
        else
        {
            TempData["RandevuHatasi"] = "Geçerli bir tarih ve başlangıç saati seçin.";
        }
        return RedirectToAction(nameof(Al), new { hayvanId, hizmetId, tarih = tarih.ToString("yyyy-MM-dd") });
    }

    [HttpPost, Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Duzenle([FromRoute] int id, DateOnly? tarih, TimeOnly? baslangic)
    {
        if (!await db.Randevular.AnyAsync(r => r.Id == id && r.Hayvan!.SahipId == KullaniciId))
            return NotFound();
        if (ModelState.IsValid && tarih.HasValue && baslangic.HasValue)
        {
            var sonuc = await servis.ZamanDegistirAsync(id, KullaniciId, tarih.Value.ToDateTime(baslangic.Value));
            if (sonuc.Kayit != null)
            {
                TempData["Mesaj"] = "Randevu kaydedildi.";
                return RedirectToAction(nameof(Index));
            }
            TempData["RandevuHatasi"] = sonuc.Hata;
        }
        else
        {
            TempData["RandevuHatasi"] = "Geçerli bir tarih ve başlangıç saati seçin.";
        }

        return RedirectToAction(nameof(Duzenle), new { id, tarih = tarih?.ToString("yyyy-MM-dd") });
    }

    [HttpGet, Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Duzenle([FromRoute] int id, DateOnly? tarih)
    {
        var kayit = await Randevular.SingleOrDefaultAsync(r => r.Id == id && r.Hayvan!.SahipId == KullaniciId);
        if (kayit == null) return NotFound();
        var simdi = saat.GetLocalNow().DateTime;
        if (!kayit.Duzenlenebilir(simdi))
        {
            TempData["Hata"] = "Yalnızca başlamamış bekleyen veya onaylı randevular düzenlenebilir.";
            return RedirectToAction(nameof(Index));
        }

        var bugun = DateOnly.FromDateTime(simdi);
        var secilen = tarih ?? DateOnly.FromDateTime(kayit.Baslangic);
        if (secilen < bugun)
            ModelState.AddModelError(nameof(tarih), "Bugünü veya ileri bir tarihi seçin.");
        var saatler = ModelState.IsValid ? await servis.RandevuIcinUygunSaatlerAsync(kayit, secilen) : [];
        return View(new RandevuDuzenleme(kayit, bugun, secilen, saatler));
    }

    [HttpPost, Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Sil([FromRoute] int id)
    {
        var sonuc = await servis.SilAsync(id, KullaniciId);
        if (sonuc == RandevuIslemi.Bulunamadi) return NotFound();
        if (sonuc == RandevuIslemi.Basarili)
            TempData["Mesaj"] = "Randevu silindi.";
        else
            TempData["Hata"] = "Yalnızca iptal edilmiş veya henüz başlamamış bekleyen randevular silinebilir.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Iptal([FromRoute] int id)
    {
        var sonuc = await servis.IptalEtAsync(id, KullaniciId);
        if (sonuc == RandevuIslemi.Bulunamadi) return NotFound();
        if (sonuc == RandevuIslemi.Basarili)
            TempData["Mesaj"] = "Randevunuz iptal edildi.";
        else
            TempData["Hata"] = "Bu randevu iptal edilemez: başlamış, tamamlanmış, reddedilmiş veya zaten iptal edilmiş.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet, Authorize(Roles = Yetkililer)]
    public async Task<IActionResult> Yonetim(RandevuDurumu? durum)
    {
        var sorgu = Randevular.Include(r => r.Hayvan).ThenInclude(h => h!.Sahip).AsQueryable();
        if (!User.IsInRole(Roller.Admin))
            sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == KullaniciId);
        if (durum.HasValue)
            sorgu = sorgu.Where(r => r.Durum == durum);

        return View(new RandevuYonetim {
            Durum = durum,
            HekimHesabi = User.IsInRole(Roller.Veteriner) ? KullaniciId : null,
            Simdi = saat.GetLocalNow().DateTime,
            Kayitlar = await sorgu.OrderBy(r => r.Durum).ThenBy(r => r.Baslangic).ToListAsync()
        });
    }

    [HttpPost, Authorize(Roles = Yetkililer)]
    public Task<IActionResult> Onayla([FromRoute] int id) => KararVer(id, true);

    [HttpPost, Authorize(Roles = Yetkililer)]
    public Task<IActionResult> Reddet([FromRoute] int id) => KararVer(id, false);

    private async Task<IActionResult> KararVer(int id, bool onay)
    {
        var sonuc = await servis.KararVerAsync(id, KullaniciId, User.IsInRole(Roller.Admin), onay);
        if (sonuc == RandevuIslemi.Bulunamadi) return NotFound();
        if (sonuc == RandevuIslemi.Basarili)
            TempData["Mesaj"] = onay ? "Randevu onaylandı." : "Randevu reddedildi.";
        else
            TempData["Hata"] = "Bu randevu için daha önce karar verilmiş.";
        return RedirectToAction(nameof(Yonetim));
    }

    [HttpGet, Authorize(Roles = Roller.Veteriner)]
    public Task<IActionResult> Muayene(int id) => MuayeneFormu(id, new MuayeneForm());

    private async Task<IActionResult> MuayeneFormu(int id, MuayeneForm form)
    {
        var kayit = await Randevular.SingleOrDefaultAsync(r => r.Id == id && r.Veteriner!.KullaniciId == KullaniciId);
        if (kayit == null) return NotFound();
        if (kayit.Durum != RandevuDurumu.Onayli || kayit.Bitis > saat.GetLocalNow().DateTime)
        {
            TempData["Hata"] = "Yalnızca süresi bitmiş, onaylı randevulara muayene notu eklenebilir.";
            return RedirectToAction(nameof(Yonetim));
        }
        form.Randevu = kayit;
        return View("Muayene", form);
    }

    [HttpPost, Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> Muayene([FromRoute] int id, MuayeneForm form)
    {
        if (!ModelState.IsValid) return await MuayeneFormu(id, form);
        var sonuc = await servis.MuayeneyiTamamlaAsync(id, KullaniciId, form.MuayeneNotu);
        if (sonuc == RandevuIslemi.Bulunamadi) return NotFound();
        if (sonuc == RandevuIslemi.Basarili)
            TempData["Mesaj"] = "Muayene tamamlandı. Not hayvanın geçmişine eklendi.";
        else
            TempData["Hata"] = "Not kaydedilemedi. Randevunun durumunu ve saatini kontrol edin.";
        return RedirectToAction(nameof(Yonetim));
    }
}

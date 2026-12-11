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

[Authorize(Roles = Roller.Uye)]
[AutoValidateAntiforgeryToken]
public class RandevuController(AppDbContext db, UserManager<ApplicationUser> users,
    IRandevuService servis, TimeProvider saat) : Controller
{
    private string SahipId => users.GetUserId(User)!;

    public async Task<IActionResult> Index() => View(await db.Randevular.AsNoTracking()
        .Where(r => r.Hayvan!.SahipId == SahipId)
        .Include(r => r.Hayvan)
        .Include(r => r.Hizmet).ThenInclude(h => h!.Klinik)
        .Include(r => r.Veteriner).ThenInclude(v => v!.Kullanici)
        .OrderByDescending(r => r.Baslangic).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Al(int? hayvanId, int? hizmetId, DateOnly? tarih)
    {
        var bugun = DateOnly.FromDateTime(saat.GetLocalNow().DateTime);
        var form = new RandevuForm {
            Bugun = bugun, Tarih = tarih ?? bugun, HayvanId = hayvanId, HizmetId = hizmetId,
            Hayvanlar = await db.Hayvanlar.Where(h => h.SahipId == SahipId).OrderBy(h => h.Ad)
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

    [HttpPost]
    public async Task<IActionResult> Al(int hayvanId, int hizmetId, DateOnly tarih, int veterinerId, TimeOnly? baslangic)
    {
        if (ModelState.IsValid && baslangic.HasValue)
        {
            var sonuc = await servis.OlusturAsync(SahipId, hayvanId, veterinerId, hizmetId, tarih.ToDateTime(baslangic.Value));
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
}

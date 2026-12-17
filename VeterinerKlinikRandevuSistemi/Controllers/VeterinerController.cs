using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.ViewModels;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = Roller.Admin)]
[AutoValidateAntiforgeryToken]
public class VeterinerController(AppDbContext db, UserManager<ApplicationUser> users) : Controller
{
    private IQueryable<Veteriner> Profiller => db.Veterinerler
        .Include(v => v.Kullanici).Include(v => v.Klinik)
        .Include(v => v.Uzmanliklar).Include(v => v.Musaitlikler)
        .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet).AsSplitQuery();

    public async Task<IActionResult> Index() => View(await db.Veterinerler.AsNoTracking()
        .Include(v => v.Kullanici).Include(v => v.Klinik)
        .OrderBy(v => v.Kullanici!.Ad).ThenBy(v => v.Kullanici!.Soyad).ToListAsync());

    public async Task<IActionResult> Detay(int id)
    {
        var profil = await Profiller.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        return profil == null ? NotFound() : View(profil);
    }

    private async Task<IActionResult> Form(VeterinerForm form)
    {
        form.Hesaplar = await db.Users.Where(u => !db.Veterinerler.Any(v => v.KullaniciId == u.Id && v.Id != form.Id))
            .OrderBy(u => u.Ad).ThenBy(u => u.Soyad)
            .Select(u => new SelectListItem(u.Ad + " " + u.Soyad + " (" + u.Email + ")", u.Id)).ToListAsync();
        form.Klinikler = await db.Klinikler.OrderBy(k => k.Ad)
            .Select(k => new SelectListItem(k.Ad, k.Id.ToString())).ToListAsync();
        form.Hizmetler = await db.Hizmetler.OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad)
            .Select(h => new SelectListItem(h.Klinik!.Ad + " / " + h.Ad, h.Id.ToString()) {
                Group = new SelectListGroup { Name = h.KlinikId.ToString() }
            }).ToListAsync();
        return View("Form", form);
    }

    [HttpGet]
    public Task<IActionResult> Ekle() => Form(new VeterinerForm());

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var v = await Profiller.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        return v == null ? NotFound() : await Form(new VeterinerForm {
            Id = v.Id, KullaniciId = v.KullaniciId, KlinikId = v.KlinikId,
            Uzmanliklar = string.Join(", ", v.Uzmanliklar.Select(u => u.Ad)),
            HizmetIdleri = v.VeterinerHizmetler.Select(h => h.HizmetId).ToArray()
        });
    }

    [HttpPost]
    public Task<IActionResult> Ekle(VeterinerForm form) => Kaydet(0, form);

    [HttpPost, ActionName("Duzenle")]
    public async Task<IActionResult> DuzenleKaydet([FromRoute] int id, VeterinerForm form) =>
        id <= 0 ? NotFound() : await Kaydet(id, form);

    private async Task<IActionResult> Kaydet(int id, VeterinerForm form)
    {
        using var tx = await db.Database.BeginTransactionAsync();
        var v = id == 0 ? new Veteriner() : await Profiller.FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        form.Id = id;
        if (id != 0) form.KullaniciId = v.KullaniciId;
        var hesap = await db.Users.FindAsync(form.KullaniciId);
        if (hesap == null || await db.Veterinerler.AnyAsync(x => x.Id != id && x.KullaniciId == form.KullaniciId))
            ModelState.AddModelError(nameof(form.KullaniciId), "Başka bir profile bağlı olmayan kayıtlı bir hesap seçin.");
        var klinik = await db.Klinikler.FindAsync(form.KlinikId);
        if (klinik == null || v.Musaitlikler.Any(m => m.BaslangicSaati < klinik.AcilisSaati || m.BitisSaati > klinik.KapanisSaati))
            ModelState.AddModelError(nameof(form.KlinikId), "Geçerli ve mevcut müsaitlik saatlerine uygun bir klinik seçin.");
        var hizmetler = form.HizmetIdleri.ToHashSet();
        if (await db.Hizmetler.CountAsync(h => hizmetler.Contains(h.Id) && h.KlinikId == form.KlinikId) != hizmetler.Count)
            ModelState.AddModelError(nameof(form.HizmetIdleri), "Yalnızca seçilen kliniğin hizmetleri atanabilir.");
        var adlar = (form.Uzmanliklar ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.CurrentCultureIgnoreCase).ToList();
        if (adlar.Any(ad => ad.Length > 100))
            ModelState.AddModelError(nameof(form.Uzmanliklar), "Her uzmanlık adı en fazla 100 karakter olabilir.");
        if (!ModelState.IsValid) return await Form(form);

        if (id == 0)
        {
            v.KullaniciId = hesap!.Id;
            if (!await users.IsInRoleAsync(hesap, Roller.Veteriner))
            {
                var sonuc = await users.AddToRoleAsync(hesap, Roller.Veteriner);
                if (!sonuc.Succeeded)
                {
                    ModelState.AddModelError("", "Veteriner rolü atanamadı.");
                    return await Form(form);
                }
            }
            db.Veterinerler.Add(v);
        }
        v.KlinikId = form.KlinikId;
        var uzmanliklar = await db.Uzmanliklar.ToListAsync();
        v.Uzmanliklar.Clear();
        foreach (var ad in adlar)
            v.Uzmanliklar.Add(uzmanliklar.FirstOrDefault(u => string.Equals(u.Ad, ad, StringComparison.CurrentCultureIgnoreCase))
                ?? new Uzmanlik { Ad = ad });

        db.VeterinerHizmetler.RemoveRange(v.VeterinerHizmetler.Where(h => !hizmetler.Contains(h.HizmetId)));
        foreach (var yeni in hizmetler.Except(v.VeterinerHizmetler.Select(h => h.HizmetId)).ToList())
            v.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = yeni });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectToAction(nameof(Detay), new { id = v.Id });
    }

    [HttpPost]
    public async Task<IActionResult> SaatEkle([FromRoute] int id, MusaitlikForm saat)
    {
        using var tx = await db.Database.BeginTransactionAsync();
        var v = await Profiller.FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        if (!ModelState.IsValid
            || saat.BaslangicSaati >= saat.BitisSaati || saat.BaslangicSaati < v.Klinik!.AcilisSaati || saat.BitisSaati > v.Klinik.KapanisSaati)
            ModelState.AddModelError("", "Klinik çalışma saatleri içinde geçerli bir gün ve saat aralığı seçin.");
        else if (v.Musaitlikler.Any(m => m.Gun == saat.Gun && m.BaslangicSaati < saat.BitisSaati && saat.BaslangicSaati < m.BitisSaati))
            ModelState.AddModelError("", "Bu aralık aynı günün başka bir müsaitliğiyle çakışıyor.");
        if (!ModelState.IsValid) return View("Detay", v);
        v.Musaitlikler.Add(new Musaitlik {
            Gun = saat.Gun!.Value, BaslangicSaati = saat.BaslangicSaati!.Value, BitisSaati = saat.BitisSaati!.Value
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> SaatSil([FromRoute] int id, int saatId)
    {
        var silinen = await db.Musaitlikler.Where(m => m.VeterinerId == id && m.Id == saatId).ExecuteDeleteAsync();
        return silinen == 0 ? NotFound() : RedirectToAction(nameof(Detay), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var v = await db.Veterinerler.AsNoTracking().Include(v => v.Kullanici).FirstOrDefaultAsync(v => v.Id == id);
        if (v == null) return NotFound();
        return await db.Randevular.AnyAsync(r => r.VeterinerId == id)
            ? RandevuluVeterineriSilemez()
            : View(v);
    }

    [HttpPost, ActionName("Sil")]
    public async Task<IActionResult> SilOnay([FromRoute] int id)
    {
        using var tx = await db.Database.BeginTransactionAsync();
        var v = await db.Veterinerler.Include(x => x.Kullanici).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
            return RandevuluVeterineriSilemez();
        if (await users.IsInRoleAsync(v.Kullanici!, Roller.Veteriner))
        {
            var sonuc = await users.RemoveFromRoleAsync(v.Kullanici!, Roller.Veteriner);
            if (!sonuc.Succeeded)
            {
                ModelState.AddModelError("", "Veteriner rolü kaldırılamadı.");
                return View("Sil", v);
            }
        }
        db.Veterinerler.Remove(v);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

    private IActionResult RandevuluVeterineriSilemez()
    {
        TempData["Hata"] = "Bu veterinere bağlı randevu kayıtları bulunduğu için veteriner profili silinemez.";
        return RedirectToAction(nameof(Index));
    }
}

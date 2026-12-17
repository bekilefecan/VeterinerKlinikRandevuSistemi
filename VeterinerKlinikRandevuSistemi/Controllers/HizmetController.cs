using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class HizmetController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Hizmetler.AsNoTracking()
        .Include(h => h.Klinik).OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad).ThenBy(h => h.Id)
        .ToListAsync());

    private async Task<IActionResult> Form(Hizmet hizmet)
    {
        var klinikler = await db.Klinikler.OrderBy(k => k.Ad).ThenBy(k => k.Id)
            .Select(k => new { k.Id, k.Ad }).ToListAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", hizmet.KlinikId);
        return View("Form", hizmet);
    }

    [HttpGet]
    public Task<IActionResult> Ekle() => Form(new Hizmet());

    [HttpPost]
    public Task<IActionResult> Ekle([Bind("Ad,SureDakika,Ucret,KlinikId")] Hizmet hizmet) =>
        Kaydet(hizmet);

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        return hizmet == null ? NotFound() : await Form(hizmet);
    }

    [HttpPost, ActionName("Duzenle")]
    public async Task<IActionResult> DuzenleKaydet([FromRoute] int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();

        await TryUpdateModelAsync(hizmet, "", h => h.Ad, h => h.SureDakika, h => h.Ucret, h => h.KlinikId);
        return await Kaydet(hizmet);
    }

    private async Task<IActionResult> Kaydet(Hizmet hizmet)
    {
        if (!ModelState.IsValid)
            return await Form(hizmet);

        using var transaction = await db.Database.BeginTransactionAsync();
        if (!await db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
        {
            ModelState.AddModelError(nameof(hizmet.KlinikId), "Seçilen klinik bulunamadı.");
            return await Form(hizmet);
        }

        if (await db.VeterinerHizmetler.AnyAsync(vh => vh.HizmetId == hizmet.Id && vh.Veteriner!.KlinikId != hizmet.KlinikId))
        {
            ModelState.AddModelError(nameof(hizmet.KlinikId), "Kliniği değiştirmeden önce hizmetin veteriner atamalarını kaldırın.");
            return await Form(hizmet);
        }

        if (hizmet.Id == 0)
            db.Hizmetler.Add(hizmet);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();
        return await db.Randevular.AnyAsync(r => r.HizmetId == id)
            ? RandevuluHizmetiSilemez()
            : View(hizmet);
    }

    [HttpPost, ActionName("Sil")]
    public async Task<IActionResult> SilOnay([FromRoute] int id)
    {
        var silinen = await db.Hizmetler
            .Where(h => h.Id == id && !db.Randevular.Any(r => r.HizmetId == h.Id))
            .ExecuteDeleteAsync();
        if (silinen == 1) return RedirectToAction(nameof(Index));
        return await db.Hizmetler.AnyAsync(h => h.Id == id) ? RandevuluHizmetiSilemez() : NotFound();
    }

    private IActionResult RandevuluHizmetiSilemez()
    {
        TempData["Hata"] = "Bu hizmete bağlı randevu kayıtları bulunduğu için hizmet silinemez.";
        return RedirectToAction(nameof(Index));
    }
}

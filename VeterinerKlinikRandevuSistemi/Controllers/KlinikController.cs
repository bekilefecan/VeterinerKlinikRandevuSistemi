using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class KlinikController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ThenBy(k => k.Id).ToListAsync());

    [HttpGet]
    public IActionResult Ekle() => View("Form", new Klinik());

    [HttpPost]
    public async Task<IActionResult> Ekle([Bind("Ad,AcilisSaati,KapanisSaati")] Klinik klinik)
    {
        if (!ModelState.IsValid)
            return View("Form", klinik);

        db.Klinikler.Add(klinik);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        return klinik == null ? NotFound() : View("Form", klinik);
    }

    [HttpPost, ActionName("Duzenle")]
    public async Task<IActionResult> DuzenleKaydet([FromRoute] int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        if (klinik == null)
            return NotFound();

        if (!await TryUpdateModelAsync(klinik, "", k => k.Ad, k => k.AcilisSaati, k => k.KapanisSaati))
            return View("Form", klinik);

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        return klinik == null ? NotFound() : View(klinik);
    }

    [HttpPost, ActionName("Sil")]
    public async Task<IActionResult> SilOnay([FromRoute] int id)
    {
        var klinik = await db.Klinikler.FindAsync(id);
        if (klinik == null)
            return NotFound();

        var silinen = await db.Klinikler
            .Where(k => k.Id == id && !k.Hizmetler.Any() && !db.Veterinerler.Any(v => v.KlinikId == k.Id))
            .ExecuteDeleteAsync();
        if (silinen == 0)
        {
            ModelState.AddModelError("", "Bu kliniğe bağlı hizmet veya veteriner bulunduğu için klinik silinemiyor.");
            return View("Sil", klinik);
        }

        return RedirectToAction(nameof(Index));
    }
}

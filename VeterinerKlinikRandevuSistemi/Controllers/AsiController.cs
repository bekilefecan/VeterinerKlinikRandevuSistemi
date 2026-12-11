using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.Services;
using VeterinerKlinikRandevuSistemi.ViewModels;

namespace VeterinerKlinikRandevuSistemi.Controllers;

// Üye, kendi hayvanlarının aşı kayıtlarını yönetir.
// Aşı kaydının sahibi, bağlı olduğu hayvanın sahibidir; tüm sorgular buna göre süzülür.
// Başkasına ait id istenirse 404 döner.
[Authorize(Roles = Roller.Uye)]
[AutoValidateAntiforgeryToken]
public class AsiController(AppDbContext db, UserManager<ApplicationUser> userManager,
                           IAsiService asiService) : Controller
{
    private string KullaniciId => userManager.GetUserId(User)!;

    private IQueryable<Hayvan> Hayvanlarim => db.Hayvanlar.Where(h => h.SahipId == KullaniciId);

    private IQueryable<AsiKaydi> Kayitlarim => db.AsiKayitlari
        .Include(a => a.Hayvan)
        .Where(a => a.Hayvan!.SahipId == KullaniciId);

    // ---------- AŞI TAKVİMİ (bekleyen dozlar) ----------
    public async Task<IActionResult> Index() =>
        View(await asiService.BekleyenDozlarAsync(KullaniciId));

    // ---------- EKLE ----------  /Asi/Ekle?hayvanId=5
    [HttpGet]
    public async Task<IActionResult> Ekle(int hayvanId)
    {
        var hayvan = await Hayvanlarim.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan == null)
            return NotFound();

        return View("Form", new AsiViewModel { HayvanId = hayvan.Id, HayvanAdi = hayvan.Ad });
    }

    [HttpPost]
    public async Task<IActionResult> Ekle([FromQuery] int hayvanId, AsiViewModel model)
    {
        var hayvan = await Hayvanlarim.FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan == null)
            return NotFound();

        model.Id = 0;
        model.HayvanId = hayvan.Id;
        model.HayvanAdi = hayvan.Ad;

        if (!ModelState.IsValid)
            return View("Form", model);

        // Kurallar ve kayıt serviste (MCP aracı asi_kaydi_ekle de aynı metodu kullanır)
        var sonuc = await asiService.EkleAsync(KullaniciId, hayvan.Id, model.AsiAdi,
            model.YapilmaTarihi!.Value, model.SonrakiDozTarihi);
        if (!sonuc.Basarili)
        {
            HatalariEkle(sonuc.Hatalar);
            return View("Form", model);
        }

        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return HayvanDetayina(hayvan.Id);
    }

    // ---------- DÜZENLE ----------
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await Kayitlarim.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null)
            return NotFound();

        return View("Form", new AsiViewModel
        {
            Id = kayit.Id,
            HayvanId = kayit.HayvanId,
            HayvanAdi = kayit.Hayvan!.Ad,
            AsiAdi = kayit.AsiAdi,
            YapilmaTarihi = kayit.YapilmaTarihi,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi
        });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, AsiViewModel model)
    {
        var kayit = await Kayitlarim.FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null)
            return NotFound();

        // Hayvan formdan alınmaz: kayıt başka bir hayvana taşınamaz
        model.Id = kayit.Id;
        model.HayvanId = kayit.HayvanId;
        model.HayvanAdi = kayit.Hayvan!.Ad;

        if (ModelState.IsValid)
            HatalariEkle(asiService.KurallariDenetle(kayit.Hayvan, model.AsiAdi,
                model.YapilmaTarihi!.Value, model.SonrakiDozTarihi));
        if (!ModelState.IsValid)
            return View("Form", model);

        Doldur(kayit, model);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return HayvanDetayina(kayit.HayvanId);
    }

    // ---------- SİL ----------
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await Kayitlarim.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        return kayit == null ? NotFound() : View(kayit);
    }

    [HttpPost, ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var kayit = await Kayitlarim.FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null)
            return NotFound();

        var hayvanId = kayit.HayvanId;
        db.AsiKayitlari.Remove(kayit);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return HayvanDetayina(hayvanId);
    }

    // ---------- YARDIMCILAR ----------

    private static void Doldur(AsiKaydi kayit, AsiViewModel model)
    {
        kayit.AsiAdi = model.AsiAdi.Trim();
        kayit.YapilmaTarihi = model.YapilmaTarihi!.Value.Date;
        kayit.SonrakiDozTarihi = model.SonrakiDozTarihi?.Date;
    }

    // Servisin kural hatalarını ilgili form alanının altına yaz
    private void HatalariEkle(IEnumerable<AlanHatasi> hatalar)
    {
        foreach (var hata in hatalar)
            ModelState.AddModelError(hata.Alan, hata.Mesaj);
    }

    private IActionResult HayvanDetayina(int hayvanId) =>
        RedirectToAction("Detay", "Hayvan", new { id = hayvanId });
}

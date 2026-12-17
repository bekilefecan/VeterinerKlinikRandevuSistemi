using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.ViewModels;

namespace VeterinerKlinikRandevuSistemi.Controllers;

// Üye (hayvan sahibi) kendi hayvanlarını yönetir.
//
// YETKİ KURALI: Her sorgu "SahipId == giriş yapan kullanıcı" ile süzülür (Benimkiler).
// Adres çubuğunda başka bir hayvanın id'si yazılırsa kayıt bulunamaz ve 404 döner.
// 403 yerine 404 vermemizin sebebi, başkasının hayvanının var olup olmadığını sızdırmamaktır.
[Authorize(Roles = Roller.Uye)]
[AutoValidateAntiforgeryToken]
public class HayvanController(AppDbContext db, UserManager<ApplicationUser> userManager,
                              IWebHostEnvironment env) : Controller
{
    private const long MaksFotoBoyutu = 2 * 1024 * 1024; // 2 MB
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const string FotoKlasoru = "uploads/hayvanlar";

    private string KullaniciId => userManager.GetUserId(User)!;

    // Sadece giriş yapan kullanıcının hayvanları
    private IQueryable<Hayvan> Benimkiler => db.Hayvanlar.Where(h => h.SahipId == KullaniciId);

    // ---------- LİSTE ----------
    public async Task<IActionResult> Index() =>
        View(await Benimkiler.AsNoTracking()
            .Include(h => h.AsiKayitlari)
            .OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .ToListAsync());

    // ---------- DETAY ----------
    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await Benimkiler.AsNoTracking()
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular.Where(r => r.Durum == RandevuDurumu.Tamamlandi))
                .ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular.Where(r => r.Durum == RandevuDurumu.Tamamlandi))
                .ThenInclude(r => r.Veteriner).ThenInclude(v => v!.Kullanici)
            .AsSplitQuery()
            .FirstOrDefaultAsync(h => h.Id == id);

        return hayvan == null ? NotFound() : View(hayvan);
    }

    // ---------- EKLE ----------
    [HttpGet]
    public IActionResult Ekle() => View("Form", new HayvanViewModel());

    [HttpPost]
    public async Task<IActionResult> Ekle(HayvanViewModel model)
    {
        FotografiDogrula(model);
        if (!ModelState.IsValid)
            return View("Form", model);

        var hayvan = new Hayvan { SahipId = KullaniciId };
        Doldur(hayvan, model);
        hayvan.FotografYolu = await FotografiKaydetAsync(model.Fotograf);

        db.Hayvanlar.Add(hayvan);
        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} eklendi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    // ---------- DÜZENLE ----------
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await Benimkiler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return NotFound();

        return View("Form", new HayvanViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotograf = hayvan.FotografYolu
        });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, HayvanViewModel model)
    {
        // Önce hayvanın gerçekten bu kullanıcıya ait olduğunu doğrula
        var hayvan = await Benimkiler.FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return NotFound();

        model.Id = id;
        model.MevcutFotograf = hayvan.FotografYolu;

        FotografiDogrula(model);
        if (!ModelState.IsValid)
            return View("Form", model);

        Doldur(hayvan, model);

        if (model.Fotograf is { Length: > 0 })
        {
            var eskiFoto = hayvan.FotografYolu;
            hayvan.FotografYolu = await FotografiKaydetAsync(model.Fotograf);
            FotografiSil(eskiFoto);
        }

        await db.SaveChangesAsync();

        TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    // ---------- SİL ----------
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await Benimkiler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();
        return await db.Randevular.AnyAsync(r => r.HayvanId == id)
            ? RandevuluHayvaniSilemez(id)
            : View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        using var tx = await db.Database.BeginTransactionAsync();
        var hayvan = await Benimkiler.FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return NotFound();
        if (await db.Randevular.AnyAsync(r => r.HayvanId == id))
            return RandevuluHayvaniSilemez(id);

        var foto = hayvan.FotografYolu;
        db.Hayvanlar.Remove(hayvan); // aşı kayıtları cascade ile silinir
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        FotografiSil(foto);

        TempData["Mesaj"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult RandevuluHayvaniSilemez(int id)
    {
        TempData["Hata"] = "Randevu kaydı bulunan hayvan silinemez. Randevu ve muayene geçmişi korunur.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // ---------- YARDIMCILAR ----------

    private static void Doldur(Hayvan hayvan, HayvanViewModel model)
    {
        hayvan.Ad = model.Ad.Trim();
        hayvan.Tur = model.Tur;
        hayvan.Irk = string.IsNullOrWhiteSpace(model.Irk) ? null : model.Irk.Trim();
        hayvan.DogumTarihi = model.DogumTarihi!.Value.Date;
        hayvan.Kilo = model.Kilo!.Value;
    }

    private void FotografiDogrula(HayvanViewModel model)
    {
        var dosya = model.Fotograf;
        if (dosya == null || dosya.Length == 0)
            return;

        if (dosya.Length > MaksFotoBoyutu)
            ModelState.AddModelError(nameof(model.Fotograf), "Fotoğraf en fazla 2 MB olabilir.");

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti) || !dosya.ContentType.StartsWith("image/"))
            ModelState.AddModelError(nameof(model.Fotograf), "Sadece jpg, png veya webp yüklenebilir.");
    }

    // Dosya adını kullanıcıdan almayız; rastgele bir ad üretiriz (yol saldırılarına karşı).
    private async Task<string?> FotografiKaydetAsync(IFormFile? dosya)
    {
        if (dosya == null || dosya.Length == 0)
            return null;

        var klasor = Path.Combine(env.WebRootPath, FotoKlasoru);
        Directory.CreateDirectory(klasor);

        var dosyaAdi = Guid.NewGuid().ToString("N") + Path.GetExtension(dosya.FileName).ToLowerInvariant();
        await using var akis = System.IO.File.Create(Path.Combine(klasor, dosyaAdi));
        await dosya.CopyToAsync(akis);

        return "/" + FotoKlasoru + "/" + dosyaAdi;
    }

    private void FotografiSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol))
            return;

        var tamYol = Path.Combine(env.WebRootPath, FotoKlasoru, Path.GetFileName(yol));
        if (System.IO.File.Exists(tamYol))
            System.IO.File.Delete(tamYol);
    }
}

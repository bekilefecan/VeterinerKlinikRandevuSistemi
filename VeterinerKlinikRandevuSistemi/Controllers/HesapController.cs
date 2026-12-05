using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.ViewModels;

namespace VeterinerKlinikRandevuSistemi.Controllers
{
    // Kayıt, giriş, çıkış işlemleri.
    public class HesapController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public HesapController(UserManager<ApplicationUser> userManager,
                               SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // ---------- KAYIT ----------

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Kayit()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kayit(KayitViewModel model)
        {
            // Sunucu tarafı doğrulama: JavaScript kapalı olsa bile kurallar çalışır
            if (!ModelState.IsValid)
                return View(model);

            var kullanici = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                Ad = model.Ad.Trim(),
                Soyad = model.Soyad.Trim(),
                PhoneNumber = model.Telefon
            };

            var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);
            if (!sonuc.Succeeded)
            {
                // Identity'nin İngilizce mesajlarından en sık olanı Türkçeleştir.
                // E-posta aynı zamanda kullanıcı adı olduğu için iki hata birden gelir; Distinct ile tek gösterilir.
                var mesajlar = sonuc.Errors
                    .Select(h => h.Code is "DuplicateEmail" or "DuplicateUserName"
                        ? "Bu e-posta adresiyle zaten bir hesap var."
                        : h.Description)
                    .Distinct();

                foreach (var mesaj in mesajlar)
                    ModelState.AddModelError(string.Empty, mesaj);
                return View(model);
            }

            // Kayıt olan herkes "Üye" (hayvan sahibi) rolünü alır.
            // Admin ve Veteriner rolleri yalnızca admin panelinden verilir.
            await _userManager.AddToRoleAsync(kullanici, Roller.Uye);
            await _signInManager.SignInAsync(kullanici, isPersistent: false);

            TempData["Mesaj"] = $"Hoş geldiniz, {kullanici.Ad}! Kaydınız oluşturuldu.";
            return RedirectToAction("Index", "Home");
        }

        // ---------- GİRİŞ ----------

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Giris(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View(new GirisViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(GirisViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var sonuc = await _signInManager.PasswordSignInAsync(
                model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);

            if (sonuc.Succeeded)
            {
                // Açık yönlendirme (open redirect) saldırısına karşı sadece site içi adrese dön
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    return LocalRedirect(model.ReturnUrl);

                return RedirectToAction("Index", "Home");
            }

            if (sonuc.IsLockedOut)
                ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme. Lütfen birkaç dakika sonra tekrar deneyin.");
            else
                // Hangisinin yanlış olduğunu söylemiyoruz (e-posta var mı yok mu belli olmasın)
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");

            return View(model);
        }

        // ---------- ÇIKIŞ ----------

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // ---------- YETKİ YOK ----------

        [HttpGet]
        public IActionResult ErisimEngellendi()
        {
            return View();
        }
    }
}

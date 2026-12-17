using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Data
{
    // Uygulama açılırken veritabanını günceller, rolleri ve admin hesabını oluşturur.
    // Zaten varsa tekrar oluşturmaz.
    public static class BaslangicVerisi
    {
        // Ödevde istenen admin bilgileri
        private const string AdminEmail = "B241210081@sakarya.edu.tr";
        private const string AdminSifre = "sau";

        public static async Task OlusturAsync(IServiceProvider services, bool demoVerisiEtkin)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // Bekleyen migration'ları uygula (veritabanı yoksa oluşturur)
            await db.Database.MigrateAsync();

            // Rolleri oluştur
            foreach (var rol in Roller.Hepsi)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole(rol));
            }

            // Admin hesabını oluştur
            var admin = await userManager.FindByEmailAsync(AdminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = AdminEmail,
                    Email = AdminEmail,
                    EmailConfirmed = true,
                    Ad = "Sistem",
                    Soyad = "Yöneticisi"
                };

                var sonuc = await userManager.CreateAsync(admin, AdminSifre);
                if (!sonuc.Succeeded)
                    throw new InvalidOperationException("Admin oluşturulamadı: " +
                        string.Join(", ", sonuc.Errors.Select(e => e.Description)));
            }

            if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
                await userManager.AddToRoleAsync(admin, Roller.Admin);

            if (demoVerisiEtkin)
                await DemoVerisi.OlusturAsync(db, userManager, admin.Id, services.GetRequiredService<TimeProvider>());
        }
    }
}

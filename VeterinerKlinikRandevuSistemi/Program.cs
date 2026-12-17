using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Mcp;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddScoped<IRandevuService, RandevuService>();
            builder.Services.AddScoped<RaporService>();

            // Veritabanı: SQLite (bağlantı dizesi appsettings.json'da, parola içermez)
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

            // Kimlik doğrulama: ASP.NET Core Identity + roller
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
                {
                    // Ödevdeki admin şifresi "sau" olduğu için şifre kuralları gevşetildi
                    options.Password.RequiredLength = 3;
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireNonAlphanumeric = false;
                    options.User.RequireUniqueEmail = true;
                })
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

            // Admin bir hesabı kilitlediğinde / yetkisini aldığında açık oturum en geç 1 dakikada düşsün
            // (varsayılan 30 dakika)
            builder.Services.Configure<SecurityStampValidatorOptions>(options =>
                options.ValidationInterval = TimeSpan.FromMinutes(1));

            // Giriş yapılmamışsa / yetki yoksa yönlendirilecek sayfalar
            // İş kuralları servis katmanında (MVC, API ve MCP aynı servisleri kullanacak)
            builder.Services.AddScoped<IAsiService, AsiService>();

            // ---------- MCP sunucusu (yapay zekâ asistanı için araçlar) ----------
            // İstemci, web sitesinden aldığı kişisel anahtarla bağlanır: "Authorization: Bearer vk_..."
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<McpAnahtarService>();
            builder.Services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, McpAnahtarAuthHandler>(McpAnahtarAuthHandler.Sema, null);
            builder.Services.AddMcpServer()
                .WithHttpTransport() // Streamable HTTP, her istek kendi kimliğiyle değerlendirilir (stateless)
                .WithTools<VeterinerMcpAraclari>();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Hesap/Giris";
                options.LogoutPath = "/Hesap/Cikis";
                options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
            });

            var app = builder.Build();

            // Migration'ları uygula, rolleri ve admin hesabını oluştur
            var demoVerisiEtkin = app.Environment.IsDevelopment()
                && app.Configuration.GetValue("DemoVeri:Etkin", true);
            await BaslangicVerisi.OlusturAsync(app.Services, demoVerisiEtkin);

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseWhen(
                ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
                branch => branch.UseStatusCodePagesWithReExecute("/Home/Durum/{0}"));
            app.UseRouting();

            app.UseAuthentication(); // Önce kimlik, sonra yetki
            app.UseAuthorization();

            app.UseStaticFiles(); // Çalışma anında yüklenen hayvan fotoğrafları için
            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            // MCP ucu: SADECE anahtar şemasıyla ve Üye rolüyle erişilir (tarayıcı çerezi burada geçmez)
            app.MapMcp("/mcp").RequireAuthorization(policy => policy
                .AddAuthenticationSchemes(McpAnahtarAuthHandler.Sema)
                .RequireAuthenticatedUser()
                .RequireRole(Roller.Uye));

            await app.RunAsync();
        }
    }
}

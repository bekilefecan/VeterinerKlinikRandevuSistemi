using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Mcp
{
    // "Authorization: Bearer vk_..." başlığını okuyup kullanıcıyı doğrulayan kimlik doğrulama şeması.
    // Sadece /mcp ucunda kullanılır; sitenin geri kalanı Identity çerezini kullanmaya devam eder.
    public class McpAnahtarAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        McpAnahtarService anahtarService,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string Sema = "McpAnahtari";

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var baslik = Request.Headers.Authorization.ToString();
            if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return AuthenticateResult.NoResult();

            var kullanici = await anahtarService.KullaniciBulAsync(baslik["Bearer ".Length..].Trim());
            if (kullanici == null)
                return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");

            // Admin hesabı kilitlediyse anahtar da çalışmaz
            if (await userManager.IsLockedOutAsync(kullanici))
                return AuthenticateResult.Fail("Hesap kilitli.");

            // Roller dahil, normal girişteki kimliğin aynısı oluşturulur
            var kimlik = await signInManager.CreateUserPrincipalAsync(kullanici);
            return AuthenticateResult.Success(new AuthenticationTicket(kimlik, Sema));
        }
    }
}

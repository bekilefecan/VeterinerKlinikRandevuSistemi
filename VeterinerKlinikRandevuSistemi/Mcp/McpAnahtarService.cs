using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Mcp
{
    // MCP istemcisinin (Claude Desktop, MCP Inspector...) kullanıcı adına bağlanması için
    // kişisel erişim anahtarı. Tarayıcı çerezi MCP istemcisinde olmadığı için anahtar kullanılır.
    //
    // - Anahtar sadece oluşturulduğunda BİR KEZ gösterilir.
    // - Veritabanında anahtarın kendisi değil SHA-256 özeti saklanır (veritabanı sızsa bile anahtar ele geçmez).
    // - Identity'nin hazır AspNetUserTokens tablosu kullanılır, yeni tablo / migration gerekmez.
    public class McpAnahtarService(UserManager<ApplicationUser> userManager, AppDbContext db)
    {
        private const string Saglayici = "McpErisim";
        private const string TokenAdi = "AnahtarOzeti";
        private const string Onek = "vk_";

        public async Task<string> YeniAnahtarUretAsync(ApplicationUser kullanici)
        {
            var anahtar = Onek + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            // Varsa eskisinin yerine geçer: eski anahtar artık çalışmaz
            await userManager.SetAuthenticationTokenAsync(kullanici, Saglayici, TokenAdi, Ozet(anahtar));
            return anahtar;
        }

        public async Task<bool> AnahtariVarMiAsync(ApplicationUser kullanici) =>
            await userManager.GetAuthenticationTokenAsync(kullanici, Saglayici, TokenAdi) != null;

        public Task IptalEtAsync(ApplicationUser kullanici) =>
            userManager.RemoveAuthenticationTokenAsync(kullanici, Saglayici, TokenAdi);

        // Gelen anahtarın sahibini bulur; geçersizse null
        public async Task<ApplicationUser?> KullaniciBulAsync(string anahtar)
        {
            if (string.IsNullOrWhiteSpace(anahtar) || !anahtar.StartsWith(Onek))
                return null;

            var ozet = Ozet(anahtar);
            var kullaniciId = await db.UserTokens
                .Where(t => t.LoginProvider == Saglayici && t.Name == TokenAdi && t.Value == ozet)
                .Select(t => t.UserId)
                .FirstOrDefaultAsync();

            return kullaniciId == null ? null : await userManager.FindByIdAsync(kullaniciId);
        }

        private static string Ozet(string anahtar) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
    }
}

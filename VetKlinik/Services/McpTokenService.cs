using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// MCP istemcisi tarayıcı çerezini kullanamadığı için her üyeye kişisel bir erişim anahtarı veriyorum.
// Anahtarın kendisi değil SHA-256 özeti Identity'nin AspNetUserTokens tablosunda tutuluyor,
// böylece veritabanı ele geçse bile anahtarlar okunamıyor. Yeni tablo/migration gerekmedi.
public class McpTokenService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
{
    public const string Provider = "VetKlinikMcp";
    private const string HashName = "AnahtarOzeti";
    private const string CreatedName = "OlusturmaTarihi";
    private const string Prefix = "vk_";

    // Yeni anahtar üretir, eskisini geçersiz kılar. Düz anahtar sadece bu dönüşte görülür.
    public async Task<string> CreateTokenAsync(ApplicationUser user)
    {
        var token = Prefix + Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        await userManager.SetAuthenticationTokenAsync(user, Provider, HashName, Hash(token));
        await userManager.SetAuthenticationTokenAsync(user, Provider, CreatedName, DateTime.Now.ToString("O"));
        return token;
    }

    public async Task RevokeAsync(ApplicationUser user)
    {
        await userManager.RemoveAuthenticationTokenAsync(user, Provider, HashName);
        await userManager.RemoveAuthenticationTokenAsync(user, Provider, CreatedName);
    }

    // Anahtar varsa oluşturulma tarihini döner
    public async Task<DateTime?> GetCreatedAtAsync(ApplicationUser user)
    {
        var value = await userManager.GetAuthenticationTokenAsync(user, Provider, CreatedName);
        return DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var date) ? date : null;
    }

    public async Task<ApplicationUser?> FindUserAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || !token.StartsWith(Prefix))
            return null;

        var hash = Hash(token);
        var userId = await db.UserTokens
            .Where(t => t.LoginProvider == Provider && t.Name == HashName && t.Value == hash)
            .Select(t => t.UserId)
            .FirstOrDefaultAsync();

        return userId == null ? null : await userManager.FindByIdAsync(userId);
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

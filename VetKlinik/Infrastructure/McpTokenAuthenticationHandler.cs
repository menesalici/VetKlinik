using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Infrastructure;

// "Authorization: Bearer vk_..." başlığındaki kişisel anahtarı doğrular.
// Kullanıcı bulunursa rolleriyle birlikte normal girişteki gibi bir ClaimsPrincipal oluşturuyorum,
// böylece servis katmanındaki sahiplik kontrolleri aynen çalışıyor.
public class McpTokenAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    McpTokenService tokenService,
    SignInManager<ApplicationUser> signInManager)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "McpToken";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? header = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var user = await tokenService.FindUserAsync(header["Bearer ".Length..].Trim());
        if (user == null)
            return AuthenticateResult.Fail("Geçersiz erişim anahtarı.");

        var principal = await signInManager.CreateUserPrincipalAsync(user);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}

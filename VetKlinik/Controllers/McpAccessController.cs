using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üyenin MCP istemcisi (Claude Desktop, MCP Inspector vb.) için kişisel erişim anahtarı sayfası
[Authorize(Roles = Roles.Member)]
public class McpAccessController(UserManager<ApplicationUser> userManager, McpTokenService tokenService) : Controller
{
    public async Task<IActionResult> Index() => View(await BuildModelAsync(newToken: null));

    // Yeni anahtar üretir. Anahtar sadece bu cevapta gösterilir, yönlendirme yapmıyorum ki
    // TempData çerezine düşmesin.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create()
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var token = await tokenService.CreateTokenAsync(user);
        return View("Index", await BuildModelAsync(token));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke()
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        await tokenService.RevokeAsync(user);
        TempData["Success"] = "Erişim anahtarı iptal edildi. Bu anahtarı kullanan istemciler artık bağlanamaz.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<McpAccessViewModel> BuildModelAsync(string? newToken)
    {
        var user = await userManager.GetUserAsync(User);
        return new McpAccessViewModel
        {
            NewToken = newToken,
            CreatedAt = user == null ? null : await tokenService.GetCreatedAtAsync(user),
            ServerUrl = $"{Request.Scheme}://{Request.Host}/mcp"
        };
    }
}

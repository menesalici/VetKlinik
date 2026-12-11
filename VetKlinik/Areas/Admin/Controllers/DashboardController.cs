using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Admin panelinin giriş sayfası, sadece Admin rolü girebilir
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class DashboardController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewData["ServiceCount"] = await db.Services.CountAsync();
        ViewData["VetCount"] = await db.Veterinarians.CountAsync();
        ViewData["PetCount"] = await db.Pets.CountAsync();
        ViewData["PendingCount"] = await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending);
        return View();
    }
}

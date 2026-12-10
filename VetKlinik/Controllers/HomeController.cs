using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new HomeViewModel
        {
            Clinic = await db.Clinics.AsNoTracking().FirstOrDefaultAsync(),
            Services = await db.Services.AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync(),
            Veterinarians = await db.Veterinarians.AsNoTracking()
                .Where(v => v.IsActive)
                .Include(v => v.Specialties)
                .OrderBy(v => v.FirstName)
                .ToListAsync()
        };
        return View(model);
    }

    // 404, 403 vb. durum kodları için ortak sayfa
    public IActionResult HttpStatus(int code)
    {
        ViewData["Code"] = code;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

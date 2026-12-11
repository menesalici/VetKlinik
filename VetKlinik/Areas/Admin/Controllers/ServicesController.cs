using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Klinik hizmetlerinin yönetimi (ekle, listele, düzenle, sil)
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ServicesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search)
    {
        var query = db.Services.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.Name.Contains(search));

        ViewData["Search"] = search;
        return View(await query.OrderBy(s => s.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var service = await db.Services.AsNoTracking()
            .Include(s => s.Veterinarians)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service == null)
            return NotFound();

        ViewData["AppointmentCount"] = await db.Appointments.CountAsync(a => a.ServiceId == id);
        return View(service);
    }

    public IActionResult Create()
    {
        return View(new Service { DurationMinutes = 30 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description,DurationMinutes,Price,IsActive")] Service service)
    {
        if (await db.Services.AnyAsync(s => s.Name == service.Name))
            ModelState.AddModelError(nameof(Service.Name), "Bu isimde bir hizmet zaten var.");

        if (!ModelState.IsValid)
            return View(service);

        db.Services.Add(service);
        await db.SaveChangesAsync();

        TempData["Success"] = $"\"{service.Name}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service == null)
            return NotFound();

        return View(service);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,DurationMinutes,Price,IsActive")] Service service)
    {
        if (id != service.Id)
            return BadRequest();

        if (await db.Services.AnyAsync(s => s.Name == service.Name && s.Id != id))
            ModelState.AddModelError(nameof(Service.Name), "Bu isimde bir hizmet zaten var.");

        if (!ModelState.IsValid)
            return View(service);

        var existing = await db.Services.FindAsync(id);
        if (existing == null)
            return NotFound();

        existing.Name = service.Name;
        existing.Description = service.Description;
        existing.DurationMinutes = service.DurationMinutes;
        existing.Price = service.Price;
        existing.IsActive = service.IsActive;
        await db.SaveChangesAsync();

        TempData["Success"] = $"\"{existing.Name}\" hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (service == null)
            return NotFound();

        ViewData["AppointmentCount"] = await db.Appointments.CountAsync(a => a.ServiceId == id);
        return View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service == null)
            return NotFound();

        // Randevusu olan hizmet silinirse geçmiş kayıtlar bozulur, bu yüzden pasife alınmasını istiyorum
        if (await db.Appointments.AnyAsync(a => a.ServiceId == id))
        {
            TempData["Error"] = "Bu hizmete ait randevular olduğu için silinemez. Bunun yerine hizmeti pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        db.Services.Remove(service);
        await db.SaveChangesAsync();

        TempData["Success"] = $"\"{service.Name}\" hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }
}

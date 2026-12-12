using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Hekim uzmanlık alanlarının yönetimi
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class SpecialtiesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var specialties = await db.Specialties.AsNoTracking()
            .Include(s => s.Veterinarians)
            .OrderBy(s => s.Name)
            .ToListAsync();
        return View(specialties);
    }

    public IActionResult Create() => View(new Specialty());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Specialty specialty)
    {
        if (await db.Specialties.AnyAsync(s => s.Name == specialty.Name))
            ModelState.AddModelError(nameof(Specialty.Name), "Bu uzmanlık alanı zaten var.");

        if (!ModelState.IsValid)
            return View(specialty);

        db.Specialties.Add(specialty);
        await db.SaveChangesAsync();
        TempData["Success"] = $"\"{specialty.Name}\" eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var specialty = await db.Specialties.FindAsync(id);
        return specialty == null ? NotFound() : View(specialty);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Specialty specialty)
    {
        if (id != specialty.Id)
            return BadRequest();

        if (await db.Specialties.AnyAsync(s => s.Name == specialty.Name && s.Id != id))
            ModelState.AddModelError(nameof(Specialty.Name), "Bu uzmanlık alanı zaten var.");

        if (!ModelState.IsValid)
            return View(specialty);

        var existing = await db.Specialties.FindAsync(id);
        if (existing == null)
            return NotFound();

        existing.Name = specialty.Name;
        await db.SaveChangesAsync();
        TempData["Success"] = "Uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var specialty = await db.Specialties.AsNoTracking()
            .Include(s => s.Veterinarians)
            .FirstOrDefaultAsync(s => s.Id == id);
        return specialty == null ? NotFound() : View(specialty);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var specialty = await db.Specialties.FindAsync(id);
        if (specialty == null)
            return NotFound();

        // Silinince hekimlerle bağlantısı da ara tablodan otomatik silinir
        db.Specialties.Remove(specialty);
        await db.SaveChangesAsync();
        TempData["Success"] = $"\"{specialty.Name}\" silindi.";
        return RedirectToAction(nameof(Index));
    }
}

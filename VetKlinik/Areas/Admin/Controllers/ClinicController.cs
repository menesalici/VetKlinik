using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Areas.Admin.Controllers;

// Tek klinik olduğu için sadece bilgileri ve çalışma saatlerini düzenleme sayfası var
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class ClinicController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Edit()
    {
        var clinic = await db.Clinics.FirstOrDefaultAsync();
        if (clinic == null)
            return NotFound();

        return View(clinic);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("Id,Name,Address,Phone,OpeningTime,ClosingTime,OpenOnSunday")] Clinic model)
    {
        if (model.ClosingTime <= model.OpeningTime)
            ModelState.AddModelError(nameof(Clinic.ClosingTime), "Kapanış saati açılış saatinden sonra olmalıdır.");

        if (!ModelState.IsValid)
            return View(model);

        var clinic = await db.Clinics.FirstOrDefaultAsync(c => c.Id == model.Id);
        if (clinic == null)
            return NotFound();

        clinic.Name = model.Name;
        clinic.Address = model.Address;
        clinic.Phone = model.Phone;
        clinic.OpeningTime = model.OpeningTime;
        clinic.ClosingTime = model.ClosingTime;
        clinic.OpenOnSunday = model.OpenOnSunday;
        await db.SaveChangesAsync();

        TempData["Success"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Edit));
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Infrastructure;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Aşı kayıtları. Kayda erişim her zaman hayvanın sahibi üzerinden kontrol ediliyor.
[Authorize(Roles = Roles.Member + "," + Roles.Admin)]
public class VaccinationsController(ApplicationDbContext db, PetService petService) : Controller
{
    private string UserId => User.GetUserId();
    private bool IsAdmin => User.IsAdmin();

    public async Task<IActionResult> Create(int petId)
    {
        var pet = await petService.FindPetAsync(petId, UserId, IsAdmin);
        if (pet == null)
            return NotFound();

        ViewData["Pet"] = pet;
        return View(new Vaccination { PetId = pet.Id, DateGiven = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("PetId,VaccineName,DateGiven,NextDueDate,Notes")] Vaccination vaccination)
    {
        // PetId formdan geliyor, başkasının hayvanına aşı eklenemesin diye sahipliği kontrol ediyorum
        var pet = await petService.FindPetAsync(vaccination.PetId, UserId, IsAdmin);
        if (pet == null)
            return NotFound();

        foreach (var (field, message) in PetService.ValidateVaccination(vaccination, pet))
            ModelState.AddModelError(field, message);

        if (!ModelState.IsValid)
        {
            ViewData["Pet"] = pet;
            return View(vaccination);
        }

        db.Vaccinations.Add(vaccination);
        await db.SaveChangesAsync();

        TempData["Success"] = $"{vaccination.VaccineName} aşısı {pet.Name} için kaydedildi.";
        return RedirectToAction("Details", "Pets", new { id = pet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var vaccination = await petService.FindVaccinationAsync(id, UserId, IsAdmin);
        if (vaccination == null)
            return NotFound();

        ViewData["Pet"] = vaccination.Pet;
        return View(vaccination);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,VaccineName,DateGiven,NextDueDate,Notes")] Vaccination input)
    {
        if (id != input.Id)
            return BadRequest();

        var vaccination = await petService.FindVaccinationAsync(id, UserId, IsAdmin);
        if (vaccination == null)
            return NotFound();

        input.PetId = vaccination.PetId;
        foreach (var (field, message) in PetService.ValidateVaccination(input, vaccination.Pet!))
            ModelState.AddModelError(field, message);

        if (!ModelState.IsValid)
        {
            ViewData["Pet"] = vaccination.Pet;
            return View(input);
        }

        vaccination.VaccineName = input.VaccineName;
        vaccination.DateGiven = input.DateGiven;
        vaccination.NextDueDate = input.NextDueDate;
        vaccination.Notes = input.Notes;
        await db.SaveChangesAsync();

        TempData["Success"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = vaccination.PetId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var vaccination = await petService.FindVaccinationAsync(id, UserId, IsAdmin);
        return vaccination == null ? NotFound() : View(vaccination);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vaccination = await petService.FindVaccinationAsync(id, UserId, IsAdmin);
        if (vaccination == null)
            return NotFound();

        db.Vaccinations.Remove(vaccination);
        await db.SaveChangesAsync();

        TempData["Success"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "Pets", new { id = vaccination.PetId });
    }
}

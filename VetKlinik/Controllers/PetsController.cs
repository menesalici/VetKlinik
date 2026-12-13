using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Infrastructure;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Evcil hayvan işlemleri. Üye sadece kendi hayvanlarını, admin hepsini yönetir.
[Authorize(Roles = Roles.Member + "," + Roles.Admin)]
public class PetsController(
    ApplicationDbContext db,
    PetService petService,
    PhotoStorage photoStorage,
    UserManager<ApplicationUser> userManager) : Controller
{
    private string UserId => User.GetUserId();
    private bool IsAdmin => User.IsAdmin();

    public async Task<IActionResult> Index(string? search)
    {
        var query = petService.VisiblePets(UserId, IsAdmin)
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Species.Contains(search)
                                     || (IsAdmin && (p.Owner!.FirstName.Contains(search) || p.Owner.LastName.Contains(search))));

        ViewData["Search"] = search;
        return View(await query.OrderBy(p => p.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await petService.FindPetAsync(id, UserId, IsAdmin, withDetails: true);
        return pet == null ? NotFound() : View(pet);
    }

    public async Task<IActionResult> Create()
    {
        var model = new PetFormViewModel();
        await FillOwnersAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        var ownerId = await ResolveOwnerIdAsync(model);
        ValidatePet(model);

        if (!ModelState.IsValid || ownerId == null)
        {
            await FillOwnersAsync(model);
            return View(model);
        }

        var pet = new Pet
        {
            OwnerId = ownerId,
            Name = model.Name.Trim(),
            Species = model.Species.Trim(),
            Breed = model.Breed?.Trim(),
            BirthDate = model.BirthDate,
            Weight = model.Weight
        };

        if (model.Photo != null && model.Photo.Length > 0)
            pet.PhotoPath = await photoStorage.SaveAsync(model.Photo);

        db.Pets.Add(pet);
        await db.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var pet = await petService.FindPetAsync(id, UserId, IsAdmin);
        if (pet == null)
            return NotFound();

        var model = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            Weight = pet.Weight,
            CurrentPhotoPath = pet.PhotoPath,
            OwnerId = pet.OwnerId
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        // Formdan gelen id'ye güvenmiyorum, kayıt bu kullanıcıya ait mi tekrar kontrol ediyorum
        var pet = await petService.FindPetAsync(id, UserId, IsAdmin);
        if (pet == null)
            return NotFound();

        ValidatePet(model);
        model.CurrentPhotoPath = pet.PhotoPath;

        if (!ModelState.IsValid)
            return View(model);

        pet.Name = model.Name.Trim();
        pet.Species = model.Species.Trim();
        pet.Breed = model.Breed?.Trim();
        pet.BirthDate = model.BirthDate;
        pet.Weight = model.Weight;

        if (model.Photo != null && model.Photo.Length > 0)
        {
            photoStorage.Delete(pet.PhotoPath);
            pet.PhotoPath = await photoStorage.SaveAsync(model.Photo);
        }
        else if (model.RemovePhoto)
        {
            photoStorage.Delete(pet.PhotoPath);
            pet.PhotoPath = null;
        }

        await db.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var pet = await petService.FindPetAsync(id, UserId, IsAdmin, withDetails: true);
        return pet == null ? NotFound() : View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await petService.FindPetAsync(id, UserId, IsAdmin);
        if (pet == null)
            return NotFound();

        // Bekleyen veya onaylı randevusu olan hayvan silinmesin
        var hasActiveAppointment = await db.Appointments.AnyAsync(a => a.PetId == id &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));

        if (hasActiveAppointment)
        {
            TempData["Error"] = $"{pet.Name} için bekleyen veya onaylı randevu var. Önce randevuyu iptal edin.";
            return RedirectToAction(nameof(Details), new { id });
        }

        photoStorage.Delete(pet.PhotoPath);
        db.Pets.Remove(pet); // aşı kayıtları ve geçmiş randevular da silinir (cascade)
        await db.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void ValidatePet(PetFormViewModel model)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (model.BirthDate > today)
            ModelState.AddModelError(nameof(model.BirthDate), "Doğum tarihi ileri bir tarih olamaz.");
        if (model.BirthDate < today.AddYears(-100))
            ModelState.AddModelError(nameof(model.BirthDate), "Geçerli bir doğum tarihi giriniz.");

        var photoError = PhotoStorage.Validate(model.Photo);
        if (photoError != null)
            ModelState.AddModelError(nameof(model.Photo), photoError);
    }

    // Üye her zaman kendi adına ekler; admin formdan sahip seçer
    private async Task<string?> ResolveOwnerIdAsync(PetFormViewModel model)
    {
        if (!IsAdmin)
            return UserId;

        if (string.IsNullOrEmpty(model.OwnerId))
        {
            ModelState.AddModelError(nameof(model.OwnerId), "Hayvanın sahibini seçiniz.");
            return null;
        }

        var owner = await userManager.FindByIdAsync(model.OwnerId);
        if (owner == null || !await userManager.IsInRoleAsync(owner, Roles.Member))
        {
            ModelState.AddModelError(nameof(model.OwnerId), "Geçerli bir üye seçiniz.");
            return null;
        }

        return owner.Id;
    }

    private async Task FillOwnersAsync(PetFormViewModel model)
    {
        if (!IsAdmin)
            return;

        var members = await userManager.GetUsersInRoleAsync(Roles.Member);
        model.Owners = members
            .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
            .Select(u => new SelectListItem($"{u.FullName} ({u.Email})", u.Id))
            .ToList();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Infrastructure;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Areas.Admin.Controllers;

// Veteriner hekim yönetimi: hekim bilgileri, giriş hesabı, uzmanlıklar, hizmetler ve müsaitlik saatleri
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public class VeterinariansController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(int? specialtyId)
    {
        var query = db.Veterinarians.AsNoTracking()
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.User)
            .AsQueryable();

        // Uzmanlık alanına göre filtreleme
        if (specialtyId.HasValue)
            query = query.Where(v => v.Specialties.Any(s => s.Id == specialtyId));

        ViewData["SpecialtyId"] = specialtyId;
        ViewData["Specialties"] = await db.Specialties.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
        return View(await query.OrderBy(v => v.FirstName).ThenBy(v => v.LastName).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var vet = await db.Veterinarians.AsNoTracking()
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
            return NotFound();

        ViewData["AppointmentCount"] = await db.Appointments.CountAsync(a => a.VeterinarianId == id);
        return View(vet);
    }

    public async Task<IActionResult> Create()
    {
        var model = new VeterinarianFormViewModel();
        await FillOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Yeni hekim için şifre zorunludur.");

        if (await userManager.FindByEmailAsync(model.Email) != null)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle zaten bir hesap var.");

        if (!ModelState.IsValid)
        {
            await FillOptionsAsync(model);
            return View(model);
        }

        // Kullanıcı hesabı ve hekim kaydı birlikte oluşsun, biri hata verirse ikisi de geri alınsın
        await using var transaction = await db.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            PhoneNumber = model.Phone
        };

        var result = await userManager.CreateAsync(user, model.Password!);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            await FillOptionsAsync(model);
            return View(model);
        }

        await userManager.AddToRoleAsync(user, Roles.Veterinarian);

        var vet = new Veterinarian
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Title = model.Title,
            Phone = model.Phone,
            IsActive = model.IsActive,
            Specialties = await db.Specialties.Where(s => model.SelectedSpecialtyIds.Contains(s.Id)).ToListAsync(),
            Services = await db.Services.Where(s => model.SelectedServiceIds.Contains(s.Id)).ToListAsync()
        };

        db.Veterinarians.Add(vet);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = $"{vet.FullName} eklendi. Şimdi çalışma saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Availability), new { id = vet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var vet = await db.Veterinarians.AsNoTracking()
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
            return NotFound();

        var model = new VeterinarianFormViewModel
        {
            Id = vet.Id,
            FirstName = vet.FirstName,
            LastName = vet.LastName,
            Title = vet.Title,
            Phone = vet.Phone,
            IsActive = vet.IsActive,
            Email = vet.User?.Email ?? string.Empty,
            SelectedSpecialtyIds = vet.Specialties.Select(s => s.Id).ToList(),
            SelectedServiceIds = vet.Services.Select(s => s.Id).ToList()
        };
        await FillOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var vet = await db.Veterinarians
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
            return NotFound();

        var emailOwner = await userManager.FindByEmailAsync(model.Email);
        if (emailOwner != null && emailOwner.Id != vet.UserId)
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle zaten bir hesap var.");

        if (!ModelState.IsValid)
        {
            await FillOptionsAsync(model);
            return View(model);
        }

        vet.FirstName = model.FirstName.Trim();
        vet.LastName = model.LastName.Trim();
        vet.Title = model.Title;
        vet.Phone = model.Phone;
        vet.IsActive = model.IsActive;

        // Çoka çok ilişkileri seçimlere göre yeniden kuruyorum
        vet.Specialties.Clear();
        foreach (var specialty in await db.Specialties.Where(s => model.SelectedSpecialtyIds.Contains(s.Id)).ToListAsync())
            vet.Specialties.Add(specialty);

        vet.Services.Clear();
        foreach (var service in await db.Services.Where(s => model.SelectedServiceIds.Contains(s.Id)).ToListAsync())
            vet.Services.Add(service);

        if (vet.User != null)
        {
            vet.User.FirstName = vet.FirstName;
            vet.User.LastName = vet.LastName;
            vet.User.PhoneNumber = vet.Phone;

            if (!string.Equals(vet.User.Email, model.Email, StringComparison.OrdinalIgnoreCase))
            {
                await userManager.SetEmailAsync(vet.User, model.Email);
                await userManager.SetUserNameAsync(vet.User, model.Email);
            }

            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(vet.User);
                var result = await userManager.ResetPasswordAsync(vet.User, token, model.Password);
                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors)
                        ModelState.AddModelError(nameof(model.Password), error.Description);
                    await FillOptionsAsync(model);
                    return View(model);
                }
            }
        }

        await db.SaveChangesAsync();

        TempData["Success"] = $"{vet.FullName} güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var vet = await db.Veterinarians.AsNoTracking()
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
            return NotFound();

        ViewData["AppointmentCount"] = await db.Appointments.CountAsync(a => a.VeterinarianId == id);
        return View(vet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await db.Veterinarians.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null)
            return NotFound();

        // Randevu geçmişi bozulmasın diye randevusu olan hekim silinmiyor, pasife alınabilir
        if (await db.Appointments.AnyAsync(a => a.VeterinarianId == id))
        {
            TempData["Error"] = "Bu hekime ait randevular olduğu için silinemez. Bunun yerine hekimi pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        var user = vet.User;
        db.Veterinarians.Remove(vet);
        await db.SaveChangesAsync();

        // Hekimin giriş hesabını da kaldırıyorum
        if (user != null)
            await userManager.DeleteAsync(user);

        TempData["Success"] = $"{vet.FullName} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Müsaitlik saatleri ----------

    public async Task<IActionResult> Availability(int id)
    {
        var model = await BuildAvailabilityModelAsync(id);
        return model == null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability([Bind(Prefix = "NewSlot")] AvailabilityInput input)
    {
        var vet = await db.Veterinarians.FindAsync(input.VeterinarianId);
        if (vet == null)
            return NotFound();

        var clinic = await db.Clinics.AsNoTracking().FirstOrDefaultAsync();
        var key = "NewSlot.";

        if (input.EndTime <= input.StartTime)
            ModelState.AddModelError(key + nameof(input.EndTime), "Bitiş saati başlangıçtan sonra olmalıdır.");

        if (clinic != null)
        {
            if (input.StartTime < clinic.OpeningTime || input.EndTime > clinic.ClosingTime)
                ModelState.AddModelError(string.Empty,
                    $"Çalışma saatleri klinik saatleri ({clinic.OpeningTime:HH\\:mm} - {clinic.ClosingTime:HH\\:mm}) içinde olmalıdır.");

            if (input.DayOfWeek == DayOfWeek.Sunday && !clinic.OpenOnSunday)
                ModelState.AddModelError(key + nameof(input.DayOfWeek), "Klinik pazar günü kapalı.");
        }

        // Aynı gün içinde çakışan aralık olmasın
        var overlaps = await db.VetAvailabilities.AnyAsync(a =>
            a.VeterinarianId == input.VeterinarianId &&
            a.DayOfWeek == input.DayOfWeek &&
            input.StartTime < a.EndTime &&
            input.EndTime > a.StartTime);

        if (overlaps)
            ModelState.AddModelError(string.Empty, "Bu aralık, aynı gün tanımlı başka bir çalışma aralığıyla çakışıyor.");

        if (!ModelState.IsValid)
        {
            var model = await BuildAvailabilityModelAsync(input.VeterinarianId);
            model!.NewSlot = input;
            return View(nameof(Availability), model);
        }

        db.VetAvailabilities.Add(new VetAvailability
        {
            VeterinarianId = input.VeterinarianId,
            DayOfWeek = input.DayOfWeek,
            StartTime = input.StartTime,
            EndTime = input.EndTime
        });
        await db.SaveChangesAsync();

        TempData["Success"] = $"{input.DayOfWeek.ToTurkish()} {input.StartTime:HH\\:mm} - {input.EndTime:HH\\:mm} eklendi.";
        return RedirectToAction(nameof(Availability), new { id = input.VeterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id)
    {
        var slot = await db.VetAvailabilities.FindAsync(id);
        if (slot == null)
            return NotFound();

        db.VetAvailabilities.Remove(slot);
        await db.SaveChangesAsync();

        TempData["Success"] = "Çalışma aralığı silindi.";
        return RedirectToAction(nameof(Availability), new { id = slot.VeterinarianId });
    }

    private async Task<AvailabilityViewModel?> BuildAvailabilityModelAsync(int vetId)
    {
        var vet = await db.Veterinarians.AsNoTracking().FirstOrDefaultAsync(v => v.Id == vetId);
        if (vet == null)
            return null;

        var slots = await db.VetAvailabilities.AsNoTracking()
            .Where(a => a.VeterinarianId == vetId)
            .ToListAsync();

        return new AvailabilityViewModel
        {
            Veterinarian = vet,
            Clinic = await db.Clinics.AsNoTracking().FirstOrDefaultAsync(),
            // Haftayı Pazartesi'den başlatıp saate göre sıralıyorum
            Slots = slots.OrderBy(s => s.DayOfWeek.WeekOrder()).ThenBy(s => s.StartTime).ToList(),
            NewSlot = new AvailabilityInput { VeterinarianId = vetId }
        };
    }

    private async Task FillOptionsAsync(VeterinarianFormViewModel model)
    {
        model.AllSpecialties = await db.Specialties.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
        model.AllServices = await db.Services.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
    }
}

using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Infrastructure;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

// Üyenin randevu alma, listeleme, değiştirme ve iptal sayfaları.
// Kurallar AppointmentService'te, burada sadece form ve yönlendirme var.
[Authorize(Roles = Roles.Member + "," + Roles.Admin)]
public class AppointmentsController(ApplicationDbContext db, AppointmentService appointmentService, PetService petService) : Controller
{
    private string UserId => User.GetUserId();
    private bool IsAdmin => User.IsAdmin();

    // filter: "upcoming" (varsayılan), "past" veya "all"
    public async Task<IActionResult> Index(string filter = "upcoming", AppointmentStatus? status = null)
    {
        var query = appointmentService.VisibleAppointments(UserId, IsAdmin);
        var now = DateTime.Now;

        query = filter switch
        {
            "past" => query.Where(a => a.StartTime < now),
            "all" => query,
            _ => query.Where(a => a.StartTime >= now)
        };
        if (status.HasValue)
            query = query.Where(a => a.Status == status);

        var list = filter == "upcoming"
            ? await query.OrderBy(a => a.StartTime).ToListAsync()
            : await query.OrderByDescending(a => a.StartTime).ToListAsync();

        ViewData["Filter"] = filter;
        ViewData["Status"] = status;
        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await appointmentService.FindAsync(id, UserId, IsAdmin);
        return appointment == null ? NotFound() : View(appointment);
    }

    public async Task<IActionResult> Create(int? petId, int? serviceId)
    {
        var model = new AppointmentFormViewModel
        {
            PetId = petId ?? 0,
            ServiceId = serviceId ?? 0
        };
        await FillListsAsync(model);

        if (!model.Pets.Any())
        {
            TempData["Error"] = "Randevu almak için önce bir evcil hayvan eklemelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await appointmentService.CreateAsync(ToRequest(model), UserId, IsAdmin);
            if (result.NotFound)
                return NotFound();

            if (result.Succeeded)
            {
                var a = result.Appointment!;
                TempData["Success"] = $"Randevu talebiniz alındı: {a.StartTime:dd.MM.yyyy HH:mm}. Hekim onayladığında durum \"Onaylandı\" olarak görünecek.";
                return RedirectToAction(nameof(Details), new { id = a.Id });
            }

            AddErrors(result);
        }

        await FillListsAsync(model);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await appointmentService.FindAsync(id, UserId, IsAdmin);
        if (appointment == null)
            return NotFound();

        if (!AppointmentService.CanChange(appointment))
        {
            TempData["Error"] = "Sadece ileri tarihli, bekleyen veya onaylı randevular değiştirilebilir.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var model = new AppointmentFormViewModel
        {
            Id = appointment.Id,
            PetId = appointment.PetId,
            PetName = appointment.Pet?.Name,
            ServiceId = appointment.ServiceId,
            VeterinarianId = appointment.VeterinarianId,
            Date = DateOnly.FromDateTime(appointment.StartTime),
            Time = appointment.StartTime.ToString("HH:mm"),
            OwnerNote = appointment.OwnerNote
        };
        await FillListsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (ModelState.IsValid)
        {
            var result = await appointmentService.UpdateAsync(id, ToRequest(model), UserId, IsAdmin);
            if (result.NotFound)
                return NotFound();

            if (result.Succeeded)
            {
                TempData["Success"] = "Randevu güncellendi. Değişiklik sonrası tekrar onay bekliyor.";
                return RedirectToAction(nameof(Details), new { id });
            }

            AddErrors(result);
        }

        var appointment = await appointmentService.FindAsync(id, UserId, IsAdmin);
        if (appointment == null)
            return NotFound();
        model.PetId = appointment.PetId;
        model.PetName = appointment.Pet?.Name;
        await FillListsAsync(model);
        return View(model);
    }

    public async Task<IActionResult> Cancel(int id)
    {
        var appointment = await appointmentService.FindAsync(id, UserId, IsAdmin);
        if (appointment == null)
            return NotFound();

        if (!AppointmentService.CanChange(appointment))
        {
            TempData["Error"] = "Bu randevu iptal edilemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(appointment);
    }

    [HttpPost, ActionName("Cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelConfirmed(int id)
    {
        var result = await appointmentService.CancelAsync(id, UserId, IsAdmin);
        if (result.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Randevu iptal edildi.";
        else
            TempData["Error"] = result.Errors[0].Message;

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- Form içindeki jQuery istekleri için JSON uçları ----

    // Hizmet seçilince o hizmeti veren hekimler
    [HttpGet]
    public async Task<IActionResult> VetsForService(int serviceId)
    {
        var vets = await appointmentService.VetsForServiceAsync(serviceId);
        return Json(vets.Select(v => new { id = v.Id, name = v.FullName }));
    }

    // Hekim + hizmet + tarih seçilince boş saatler
    [HttpGet]
    public async Task<IActionResult> Slots(int vetId, int serviceId, string date, int? appointmentId)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            return BadRequest();

        // Düzenlemede randevunun kendi eski saati boş sayılsın, ama sadece kullanıcının kendi randevusuysa
        int? ignoreId = null;
        if (appointmentId.HasValue && await appointmentService.FindAsync(appointmentId.Value, UserId, IsAdmin) != null)
            ignoreId = appointmentId;

        var slots = await appointmentService.AvailableSlotsAsync(vetId, serviceId, day, ignoreId);
        var duration = await db.Services.Where(s => s.Id == serviceId).Select(s => s.DurationMinutes).FirstOrDefaultAsync();

        return Json(slots.Select(s => new
        {
            time = s.ToString("HH:mm"),
            label = $"{s:HH:mm} - {s.AddMinutes(duration):HH:mm}"
        }));
    }

    private static AppointmentRequest ToRequest(AppointmentFormViewModel model)
    {
        var time = TimeOnly.ParseExact(model.Time!, "HH:mm", CultureInfo.InvariantCulture);
        return new AppointmentRequest
        {
            PetId = model.PetId,
            ServiceId = model.ServiceId,
            VeterinarianId = model.VeterinarianId,
            StartTime = model.Date.ToDateTime(time),
            OwnerNote = model.OwnerNote
        };
    }

    private void AddErrors(AppointmentResult result)
    {
        foreach (var (field, message) in result.Errors)
        {
            // Servisteki StartTime hatasını formdaki Saat alanının altında gösteriyorum
            var key = field == nameof(AppointmentRequest.StartTime) ? nameof(AppointmentFormViewModel.Time) : field;
            ModelState.AddModelError(key, message);
        }
    }

    private async Task FillListsAsync(AppointmentFormViewModel model)
    {
        var pets = await petService.VisiblePets(UserId, IsAdmin)
            .Include(p => p.Owner)
            .OrderBy(p => p.Name)
            .ToListAsync();
        model.Pets = pets.Select(p => new SelectListItem(
            IsAdmin ? $"{p.Name} ({p.Species}) - {p.Owner?.FullName}" : $"{p.Name} ({p.Species})",
            p.Id.ToString()));

        var services = await db.Services
            .Where(s => s.IsActive || s.Id == model.ServiceId)
            .OrderBy(s => s.Name)
            .ToListAsync();
        model.Services = services.Select(s => new SelectListItem(
            $"{s.Name} ({s.DurationMinutes} dk · {s.Price.ToString("C0", CultureInfo.GetCultureInfo("tr-TR"))})",
            s.Id.ToString()));

        model.Veterinarians = model.ServiceId > 0
            ? (await appointmentService.VetsForServiceAsync(model.ServiceId))
                .Select(v => new SelectListItem(v.FullName, v.Id.ToString()))
            : [];
    }
}

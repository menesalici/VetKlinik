using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Infrastructure;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Hekim ve admin için randevu yönetimi: onay, red, muayene notu.
// Hekim sadece kendisine gelen randevuları görür, admin tüm randevuları.
[Authorize(Roles = Roles.Veterinarian + "," + Roles.Admin)]
public class ManageAppointmentsController(ApplicationDbContext db, AppointmentService appointmentService) : Controller
{
    private string UserId => User.GetUserId();
    private bool IsAdmin => User.IsAdmin();
    private bool IsVet => User.IsInRole(Roles.Veterinarian);

    // filter: pending (varsayılan), today, upcoming, past, all
    public async Task<IActionResult> Index(string filter = "pending", int? vetId = null, DateOnly? date = null)
    {
        var query = appointmentService.VisibleAppointments(UserId, IsAdmin, IsVet);
        var now = DateTime.Now;
        var today = DateTime.Today;

        query = filter switch
        {
            "today" => query.Where(a => a.StartTime >= today && a.StartTime < today.AddDays(1)),
            "upcoming" => query.Where(a => a.StartTime >= now),
            "past" => query.Where(a => a.StartTime < now),
            "all" => query,
            _ => query.Where(a => a.Status == AppointmentStatus.Pending)
        };

        if (date.HasValue)
        {
            var dayStart = date.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= dayStart && a.StartTime < dayStart.AddDays(1));
        }

        if (IsAdmin && vetId.HasValue)
            query = query.Where(a => a.VeterinarianId == vetId);

        var list = filter is "past" or "all"
            ? await query.OrderByDescending(a => a.StartTime).ToListAsync()
            : await query.OrderBy(a => a.StartTime).ToListAsync();

        ViewData["Filter"] = filter;
        ViewData["VetId"] = vetId;
        ViewData["Date"] = date?.ToString("yyyy-MM-dd");
        if (IsAdmin)
        {
            ViewData["Vets"] = new SelectList(
                await db.Veterinarians.OrderBy(v => v.FirstName).ToListAsync(), "Id", "FullName", vetId);
        }

        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await appointmentService.FindAsync(id, UserId, IsAdmin, IsVet);
        if (appointment == null)
            return NotFound();

        // Hekim muayene sırasında hayvanın aşı geçmişini de görebilsin
        ViewData["Vaccinations"] = await db.Vaccinations
            .Where(v => v.PetId == appointment.PetId)
            .OrderByDescending(v => v.DateGiven)
            .ToListAsync();

        return View(appointment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await appointmentService.ApproveAsync(id, UserId, IsAdmin, IsVet);
        return Finish(result, id, "Randevu onaylandı.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? rejectReason)
    {
        var result = await appointmentService.RejectAsync(id, rejectReason, UserId, IsAdmin, IsVet);
        return Finish(result, id, "Randevu reddedildi.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string? examNote)
    {
        var result = await appointmentService.CompleteAsync(id, examNote, UserId, IsAdmin, IsVet);
        return Finish(result, id, "Muayene notu kaydedildi, randevu tamamlandı.");
    }

    // Kayıt tamamen silinir, sadece admin yapabilir (yanlış açılmış kayıtlar için)
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await appointmentService.FindAsync(id, UserId, true);
        return appointment == null ? NotFound() : View(appointment);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var appointment = await db.Appointments.FindAsync(id);
        if (appointment == null)
            return NotFound();

        db.Appointments.Remove(appointment);
        await db.SaveChangesAsync();
        TempData["Success"] = "Randevu kaydı silindi.";
        return RedirectToAction(nameof(Index), new { filter = "all" });
    }

    private IActionResult Finish(AppointmentResult result, int id, string successMessage)
    {
        if (result.NotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = successMessage;
        else
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Message));

        return RedirectToAction(nameof(Details), new { id });
    }
}

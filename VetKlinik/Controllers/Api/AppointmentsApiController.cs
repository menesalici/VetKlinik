using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Infrastructure;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Randevular. Üye kendi randevularını, hekim kendisine gelenleri, admin hepsini görür.
// Oluşturma ve iptal AppointmentService üzerinden, MVC formuyla aynı çakışma kontrolleri çalışıyor.
[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsApiController(AppointmentService appointmentService) : ControllerBase
{
    private string UserId => User.GetUserId();
    private bool IsAdmin => User.IsAdmin();
    private bool IsVet => User.IsInRole(Roles.Veterinarian);

    // GET api/appointments?status=Pending&from=2026-12-01&to=2026-12-31&petId=1
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetAll(AppointmentStatus? status, DateOnly? from, DateOnly? to, int? petId)
    {
        if (from.HasValue && to.HasValue && from > to)
            return BadRequest(new { message = "from tarihi to tarihinden sonra olamaz." });

        var query = appointmentService.VisibleAppointments(UserId, IsAdmin, IsVet);

        if (status.HasValue)
            query = query.Where(a => a.Status == status);
        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime >= start);
        }
        if (to.HasValue)
        {
            var end = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartTime < end);
        }
        if (petId.HasValue)
            query = query.Where(a => a.PetId == petId);

        var list = await query.OrderBy(a => a.StartTime).ToListAsync();
        return Ok(list.Select(a => a.ToDto()).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> Get(int id)
    {
        var appointment = await appointmentService.FindAsync(id, UserId, IsAdmin, IsVet);
        return appointment == null ? NotFound(new { message = "Randevu bulunamadı." }) : Ok(appointment.ToDto());
    }

    // POST api/appointments  -> 201 Created + Location başlığı
    [HttpPost]
    [Authorize(Roles = Roles.Member + "," + Roles.Admin)]
    public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentDto dto)
    {
        var result = await appointmentService.CreateAsync(new AppointmentRequest
        {
            PetId = dto.PetId,
            ServiceId = dto.ServiceId,
            VeterinarianId = dto.VeterinarianId,
            StartTime = dto.StartTime!.Value,
            OwnerNote = dto.OwnerNote
        }, UserId, IsAdmin);

        if (result.NotFound)
            return NotFound(new { message = result.Errors[0].Message });
        if (!result.Succeeded)
            return ToValidationProblem(result);

        var created = await appointmentService.FindAsync(result.Appointment!.Id, UserId, IsAdmin);
        return CreatedAtAction(nameof(Get), new { id = created!.Id }, created.ToDto());
    }

    // POST api/appointments/5/cancel
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = Roles.Member + "," + Roles.Admin)]
    public async Task<ActionResult<AppointmentDto>> Cancel(int id)
    {
        var result = await appointmentService.CancelAsync(id, UserId, IsAdmin);
        if (result.NotFound)
            return NotFound(new { message = "Randevu bulunamadı." });
        if (!result.Succeeded)
            return ToValidationProblem(result);

        return Ok(result.Appointment!.ToDto());
    }

    // Servisten gelen hataları standart 400 ValidationProblem cevabına çeviriyor
    private ActionResult ToValidationProblem(AppointmentResult result)
    {
        foreach (var (field, message) in result.Errors)
            ModelState.AddModelError(string.IsNullOrEmpty(field) ? "appointment" : char.ToLowerInvariant(field[0]) + field[1..], message);
        return ValidationProblem(ModelState);
    }
}

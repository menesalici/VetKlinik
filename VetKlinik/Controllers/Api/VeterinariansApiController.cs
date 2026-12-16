using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Infrastructure;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Hekim listesi ve uygun saat sorguları (herkese açık, kişisel veri yok)
[ApiController]
[Route("api/veterinarians")]
public class VeterinariansApiController(ApplicationDbContext db, AppointmentService appointmentService) : ControllerBase
{
    // GET api/veterinarians?specialtyId=3&serviceId=1&day=Tuesday
    // LINQ ile uzmanlık, hizmet ve çalıştığı güne göre filtreleme
    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>> GetAll(int? specialtyId, int? serviceId, DayOfWeek? day)
    {
        var query = db.Veterinarians.Where(v => v.IsActive);

        if (specialtyId.HasValue)
            query = query.Where(v => v.Specialties.Any(s => s.Id == specialtyId));
        if (serviceId.HasValue)
            query = query.Where(v => v.Services.Any(s => s.Id == serviceId && s.IsActive));
        if (day.HasValue)
            query = query.Where(v => v.Availabilities.Any(a => a.DayOfWeek == day));

        var list = await query
            .OrderBy(v => v.FirstName).ThenBy(v => v.LastName)
            .Select(v => new VeterinarianDto(
                v.Id,
                v.Title + " " + v.FirstName + " " + v.LastName,
                v.Title,
                v.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
                v.Services.Where(s => s.IsActive).OrderBy(s => s.Name).Select(s => s.Name).ToList()))
            .ToListAsync();

        return Ok(list);
    }

    // GET api/veterinarians/2
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinarianDetailDto>> Get(int id)
    {
        var vet = await db.Veterinarians
            .Include(v => v.Specialties)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id && v.IsActive);

        if (vet == null)
            return NotFound(new { message = "Hekim bulunamadı." });

        return Ok(new VeterinarianDetailDto(
            vet.Id, vet.FullName, vet.Title, vet.Phone,
            vet.Specialties.OrderBy(s => s.Name).Select(s => s.Name).ToList(),
            vet.Services.Where(s => s.IsActive).OrderBy(s => s.Name)
                .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price)).ToList(),
            vet.Availabilities.OrderBy(a => a.DayOfWeek.WeekOrder()).ThenBy(a => a.StartTime)
                .Select(a => new WorkingHoursDto(a.DayOfWeek.ToTurkish(), a.StartTime.ToString("HH:mm"), a.EndTime.ToString("HH:mm")))
                .ToList()));
    }

    // GET api/veterinarians/available?serviceId=1&date=2026-12-18
    // Seçilen gün o hizmeti verebilecek ve en az bir boş saati olan hekimler
    [HttpGet("available")]
    public async Task<ActionResult<List<AvailableVetDto>>> Available(int serviceId, string? date)
    {
        if (!TryParseDate(date, out var day))
            return BadRequest(new { message = "date parametresi yyyy-MM-dd biçiminde olmalıdır." });

        if (!await db.Services.AnyAsync(s => s.Id == serviceId && s.IsActive))
            return NotFound(new { message = "Hizmet bulunamadı." });

        var result = new List<AvailableVetDto>();
        foreach (var vet in await appointmentService.VetsForServiceAsync(serviceId))
        {
            var slots = await appointmentService.AvailableSlotsAsync(vet.Id, serviceId, day);
            if (slots.Count > 0)
                result.Add(new AvailableVetDto(vet.Id, vet.FullName, slots.Select(s => s.ToString("HH:mm")).ToList()));
        }

        return Ok(result);
    }

    // GET api/veterinarians/1/slots?serviceId=1&date=2026-12-18
    [HttpGet("{id:int}/slots")]
    public async Task<ActionResult<List<string>>> Slots(int id, int serviceId, string? date)
    {
        if (!TryParseDate(date, out var day))
            return BadRequest(new { message = "date parametresi yyyy-MM-dd biçiminde olmalıdır." });

        if (!await db.Veterinarians.AnyAsync(v => v.Id == id && v.IsActive))
            return NotFound(new { message = "Hekim bulunamadı." });

        if (!await db.Veterinarians.AnyAsync(v => v.Id == id && v.Services.Any(s => s.Id == serviceId && s.IsActive)))
            return BadRequest(new { message = "Bu hekim seçilen hizmeti vermiyor." });

        var slots = await appointmentService.AvailableSlotsAsync(id, serviceId, day);
        return Ok(slots.Select(s => s.ToString("HH:mm")).ToList());
    }

    private static bool TryParseDate(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}

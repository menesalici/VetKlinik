using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

// Admin raporları
[ApiController]
[Route("api/reports")]
[Authorize(Roles = Roles.Admin)]
public class ReportsApiController(ApplicationDbContext db) : ControllerBase
{
    // GET api/reports/services?from=2026-12-01&to=2026-12-31&vetId=1
    // Hizmet bazında randevu sayısı ve gelir. Gelir sadece tamamlanan randevulardan hesaplanıyor.
    [HttpGet("services")]
    public async Task<ActionResult<List<ServiceReportDto>>> Services(DateOnly? from, DateOnly? to, int? vetId)
    {
        if (from.HasValue && to.HasValue && from > to)
            return BadRequest(new { message = "from tarihi to tarihinden sonra olamaz." });

        var query = db.Appointments.AsQueryable();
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
        if (vetId.HasValue)
            query = query.Where(a => a.VeterinarianId == vetId);

        // Filtreleme SQL'de yapılıyor. SQLite decimal toplamayı desteklemediği için
        // gruplama ve toplama bellekte (LINQ to Objects) yapılıyor.
        var rows = await query
            .Select(a => new { a.ServiceId, ServiceName = a.Service!.Name, a.Status, a.Price })
            .ToListAsync();

        var report = rows
            .GroupBy(r => new { r.ServiceId, r.ServiceName })
            .Select(g => new ServiceReportDto(
                g.Key.ServiceId,
                g.Key.ServiceName,
                g.Count(),
                g.Count(r => r.Status == AppointmentStatus.Completed),
                g.Count(r => r.Status is AppointmentStatus.Cancelled or AppointmentStatus.Rejected),
                g.Where(r => r.Status == AppointmentStatus.Completed).Sum(r => r.Price)))
            .OrderByDescending(r => r.TotalAppointments)
            .ThenBy(r => r.ServiceName)
            .ToList();

        return Ok(report);
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;

namespace VetKlinik.Controllers.Api;

// Herkese açık hizmet listesi
[ApiController]
[Route("api/services")]
public class ServicesApiController(ApplicationDbContext db) : ControllerBase
{
    // GET api/services?search=muayene&maxPrice=1000&maxDuration=60
    [HttpGet]
    public async Task<ActionResult<List<ServiceDto>>> GetAll(string? search, decimal? maxPrice, int? maxDuration)
    {
        var query = db.Services.Where(s => s.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.Name.Contains(search) || (s.Description != null && s.Description.Contains(search)));
        if (maxDuration.HasValue)
            query = query.Where(s => s.DurationMinutes <= maxDuration);

        var list = await query
            .OrderBy(s => s.Name)
            .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price))
            .ToListAsync();

        // SQLite decimal karşılaştırmasını SQL'e çeviremiyor, fiyat filtresini bellekte yapıyorum
        if (maxPrice.HasValue)
            list = list.Where(s => s.Price <= maxPrice).ToList();

        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ServiceDto>> Get(int id)
    {
        var service = await db.Services
            .Where(s => s.Id == id && s.IsActive)
            .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price))
            .FirstOrDefaultAsync();

        return service == null ? NotFound(new { message = "Hizmet bulunamadı." }) : Ok(service);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Infrastructure;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Giriş yapan üyenin hayvanları ve aşı takvimi. Admin tüm hayvanları görür.
// Sahiplik kontrolü PetService'te, MVC sayfalarıyla aynı kural.
[ApiController]
[Route("api/pets")]
[Authorize(Roles = Roles.Member + "," + Roles.Admin)]
public class PetsApiController(ApplicationDbContext db, PetService petService) : ControllerBase
{
    // GET api/pets?species=Kedi
    [HttpGet]
    public async Task<ActionResult<List<PetDto>>> GetAll(string? species)
    {
        var query = petService.VisiblePets(User.GetUserId(), User.IsAdmin()).Include(p => p.Owner).AsQueryable();
        if (!string.IsNullOrWhiteSpace(species))
            query = query.Where(p => p.Species == species);

        var pets = await query.OrderBy(p => p.Name).ToListAsync();
        return Ok(pets.Select(p => p.ToDto()).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PetDto>> Get(int id)
    {
        var pet = await petService.FindPetAsync(id, User.GetUserId(), User.IsAdmin(), withDetails: true);
        return pet == null ? NotFound(new { message = "Evcil hayvan bulunamadı." }) : Ok(pet.ToDto());
    }

    // GET api/pets/1/vaccinations?filter=upcoming&days=60
    // filter: all (varsayılan), past (yapılmış aşılar), upcoming (yaklaşan dozlar), overdue (gecikmiş dozlar)
    [HttpGet("{id:int}/vaccinations")]
    public async Task<ActionResult<List<VaccinationDto>>> Vaccinations(int id, string filter = "all", int days = 30)
    {
        var pet = await petService.FindPetAsync(id, User.GetUserId(), User.IsAdmin());
        if (pet == null)
            return NotFound(new { message = "Evcil hayvan bulunamadı." });

        if (days is < 1 or > 365)
            return BadRequest(new { message = "days 1 ile 365 arasında olmalıdır." });

        var today = DateOnly.FromDateTime(DateTime.Today);
        var query = db.Vaccinations.Where(v => v.PetId == pet.Id);

        query = filter switch
        {
            "all" => query,
            "past" => query.Where(v => v.DateGiven <= today),
            "upcoming" => query.Where(v => v.NextDueDate >= today && v.NextDueDate <= today.AddDays(days)),
            "overdue" => query.Where(v => v.NextDueDate < today),
            _ => null!
        };
        if (query == null)
            return BadRequest(new { message = "filter değeri all, past, upcoming veya overdue olmalıdır." });

        var list = filter == "past"
            ? await query.OrderByDescending(v => v.DateGiven).ToListAsync()
            : await query.OrderBy(v => v.NextDueDate).ThenByDescending(v => v.DateGiven).ToListAsync();

        return Ok(list.Select(v => v.ToDto(today)).ToList());
    }
}

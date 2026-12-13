using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Evcil hayvan ve aşı kayıtlarına erişim kuralları burada.
// MVC sayfaları, REST API ve MCP araçları hep bu servisi kullanacak, böylece
// "üye sadece kendi hayvanını görür" kuralı tek yerde yazılmış oluyor.
public class PetService(ApplicationDbContext db)
{
    // Admin tüm hayvanları, üye sadece kendi hayvanlarını görür
    public IQueryable<Pet> VisiblePets(string userId, bool isAdmin)
    {
        var query = db.Pets.AsQueryable();
        return isAdmin ? query : query.Where(p => p.OwnerId == userId);
    }

    // Kayıt yoksa ya da kullanıcıya ait değilse null döner.
    // Controller ikisinde de 404 döndürüyor, böylece başkasının hayvanının var olup olmadığı bile anlaşılmıyor.
    public Task<Pet?> FindPetAsync(int petId, string userId, bool isAdmin, bool withDetails = false)
    {
        var query = VisiblePets(userId, isAdmin);

        if (withDetails)
        {
            query = query
                .Include(p => p.Owner)
                .Include(p => p.Vaccinations)
                .Include(p => p.Appointments).ThenInclude(a => a.Service)
                .Include(p => p.Appointments).ThenInclude(a => a.Veterinarian);
        }

        return query.FirstOrDefaultAsync(p => p.Id == petId);
    }

    public Task<Vaccination?> FindVaccinationAsync(int vaccinationId, string userId, bool isAdmin)
    {
        var query = db.Vaccinations.Include(v => v.Pet).AsQueryable();
        if (!isAdmin)
            query = query.Where(v => v.Pet!.OwnerId == userId);

        return query.FirstOrDefaultAsync(v => v.Id == vaccinationId);
    }

    // Aşı kaydı için tarih kuralları. Hata yoksa boş liste döner.
    public static List<(string Field, string Message)> ValidateVaccination(Vaccination vaccination, Pet pet)
    {
        var errors = new List<(string, string)>();
        var today = DateOnly.FromDateTime(DateTime.Today);

        if (vaccination.DateGiven > today)
            errors.Add((nameof(Vaccination.DateGiven), "Aşı tarihi ileri bir tarih olamaz."));

        if (vaccination.DateGiven < pet.BirthDate)
            errors.Add((nameof(Vaccination.DateGiven), "Aşı tarihi hayvanın doğum tarihinden önce olamaz."));

        if (vaccination.NextDueDate.HasValue && vaccination.NextDueDate <= vaccination.DateGiven)
            errors.Add((nameof(Vaccination.NextDueDate), "Sonraki doz tarihi aşı tarihinden sonra olmalıdır."));

        return errors;
    }
}

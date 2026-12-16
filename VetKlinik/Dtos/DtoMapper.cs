using VetKlinik.Infrastructure;
using VetKlinik.Models;

namespace VetKlinik.Dtos;

// Model -> DTO dönüşümleri. API ve MCP aynı dönüşümü kullanıyor.
public static class DtoMapper
{
    public static PetDto ToDto(this Pet p) =>
        new(p.Id, p.Name, p.Species, p.Breed, p.BirthDate, p.Weight, p.Owner?.FullName);

    public static AppointmentDto ToDto(this Appointment a) =>
        new(a.Id, a.PetId, a.Pet?.Name ?? "", a.ServiceId, a.Service?.Name ?? "",
            a.VeterinarianId, a.Veterinarian?.FullName ?? "", a.StartTime, a.EndTime,
            a.DurationMinutes, a.Price, a.Status.DisplayName(), a.OwnerNote, a.RejectReason, a.ExamNote);

    // Aşının durumu: Gecikmiş / Yaklaşıyor (30 gün) / Planlandı / Tamamlandı (sonraki doz yok)
    public static VaccinationDto ToDto(this Vaccination v, DateOnly today)
    {
        int? daysLeft = v.NextDueDate.HasValue ? v.NextDueDate.Value.DayNumber - today.DayNumber : null;
        var status = daysLeft switch
        {
            null => "Tamamlandı",
            < 0 => "Gecikmiş",
            <= 30 => "Yaklaşıyor",
            _ => "Planlandı"
        };
        return new VaccinationDto(v.Id, v.VaccineName, v.DateGiven, v.NextDueDate, status, daysLeft, v.Notes);
    }
}

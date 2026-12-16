using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

// API veritabanı modellerini doğrudan döndürmüyor, sadece gerekli alanları bu DTO'larla veriyor.
// Böylece şifre, kullanıcı id'si gibi alanlar dışarı çıkmıyor ve döngüsel ilişki sorunu olmuyor.

public record ServiceDto(int Id, string Name, string? Description, int DurationMinutes, decimal Price);

public record VeterinarianDto(int Id, string FullName, string? Title, List<string> Specialties, List<string> Services);

public record WorkingHoursDto(string Day, string Start, string End);

public record VeterinarianDetailDto(int Id, string FullName, string? Title, string? Phone,
    List<string> Specialties, List<ServiceDto> Services, List<WorkingHoursDto> WorkingHours);

public record AvailableVetDto(int VeterinarianId, string FullName, List<string> AvailableTimes);

public record PetDto(int Id, string Name, string Species, string? Breed, DateOnly BirthDate, decimal Weight, string? OwnerName);

public record VaccinationDto(int Id, string VaccineName, DateOnly DateGiven, DateOnly? NextDueDate, string Status, int? DaysLeft, string? Notes);

public record AppointmentDto(int Id, int PetId, string PetName, int ServiceId, string ServiceName,
    int VeterinarianId, string VeterinarianName, DateTime StartTime, DateTime EndTime,
    int DurationMinutes, decimal Price, string Status, string? OwnerNote, string? RejectReason, string? ExamNote);

public record ServiceReportDto(int ServiceId, string ServiceName, int TotalAppointments, int CompletedAppointments,
    int CancelledOrRejected, decimal Revenue);

public class CreateAppointmentDto
{
    [Range(1, int.MaxValue, ErrorMessage = "petId zorunludur.")]
    public int PetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "serviceId zorunludur.")]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "veterinarianId zorunludur.")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "startTime zorunludur.")]
    public DateTime? StartTime { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? OwnerNote { get; set; }
}

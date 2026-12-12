using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class AvailabilityViewModel
{
    public Veterinarian Veterinarian { get; set; } = null!;
    public Clinic? Clinic { get; set; }
    public List<VetAvailability> Slots { get; set; } = new();
    public AvailabilityInput NewSlot { get; set; } = new();
}

public class AvailabilityInput
{
    public int VeterinarianId { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Display(Name = "Başlangıç")]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Display(Name = "Bitiş")]
    public TimeOnly EndTime { get; set; } = new(17, 0);
}

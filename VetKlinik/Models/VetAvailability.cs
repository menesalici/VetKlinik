using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Hekimin haftalık müsaitlik aralıkları, randevular sadece bu aralıklara alınabilir
public class VetAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly StartTime { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly EndTime { get; set; }
}

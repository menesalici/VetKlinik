using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models;

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    [Display(Name = "Başlangıç")]
    public DateTime StartTime { get; set; }

    // Bitiş = başlangıç + hizmet süresi, çakışma kontrolünde kullanılıyor
    [Display(Name = "Bitiş")]
    public DateTime EndTime { get; set; }

    // Süre ve ücreti randevu anındaki haliyle saklıyorum, hizmet fiyatı sonradan değişse de bozulmasın
    [Display(Name = "Süre (dk)")]
    public int DurationMinutes { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(500)]
    [Display(Name = "Sahip Notu")]
    public string? OwnerNote { get; set; }

    [StringLength(250)]
    [Display(Name = "Red Nedeni")]
    public string? RejectReason { get; set; }

    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? ExamNote { get; set; }

    [Display(Name = "Oluşturulma")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

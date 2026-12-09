using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Veterinarian
{
    public int Id { get; set; }

    // Hekimin giriş yaptığı kullanıcı hesabı
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string? Title { get; set; } = "Vet. Hekim";

    [Phone]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Hekim")]
    public string FullName => $"{Title} {FirstName} {LastName}".Trim();

    public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();
    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

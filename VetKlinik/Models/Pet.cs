using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models;

public class Pet
{
    public int Id { get; set; }

    // Hayvanın sahibi, yetki kontrolü bu alan üzerinden yapılacak
    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Irk")]
    public string? Breed { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo 0.01 ile 500 kg arasında olmalıdır.")]
    [Column(TypeName = "decimal(6,2)")]
    [Display(Name = "Kilo (kg)")]
    public decimal Weight { get; set; }

    [StringLength(250)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoPath { get; set; }

    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

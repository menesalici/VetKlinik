using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Hekim uzmanlık alanları (küçük hayvan, egzotik, cerrahi...)
public class Specialty
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Name { get; set; } = string.Empty;

    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.ViewModels;

public class PetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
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
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Weight { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Photo { get; set; }

    public string? CurrentPhotoPath { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool RemovePhoto { get; set; }

    // Sadece admin başka bir üye adına hayvan eklerken kullanılır
    [Display(Name = "Sahibi")]
    public string? OwnerId { get; set; }

    public List<SelectListItem> Owners { get; set; } = new();

    public static readonly string[] SpeciesOptions = ["Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Kaplumbağa", "Sürüngen", "Diğer"];
}

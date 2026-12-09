using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Vaccination
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly DateGiven { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(250)]
    [Display(Name = "Not")]
    public string? Notes { get; set; }
}

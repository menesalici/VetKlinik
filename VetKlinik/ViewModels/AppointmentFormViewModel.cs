using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetKlinik.ViewModels;

public class AppointmentFormViewModel
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen evcil hayvan seçin.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen hekim seçin.")]
    [Display(Name = "Hekim")]
    public int VeterinarianId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    // "14:30" gibi, uygun saatler listesinden seçiliyor
    [Required(ErrorMessage = "Lütfen bir saat seçin.")]
    [RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Saat SS:dd biçiminde olmalıdır.")]
    [Display(Name = "Saat")]
    public string? Time { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Notunuz (şikayet, istek vb.)")]
    public string? OwnerNote { get; set; }

    public IEnumerable<SelectListItem> Pets { get; set; } = [];
    public IEnumerable<SelectListItem> Services { get; set; } = [];
    public IEnumerable<SelectListItem> Veterinarians { get; set; } = [];

    // Düzenlemede hayvan değiştirilemiyor, sadece adı gösteriliyor
    public string? PetName { get; set; }
}

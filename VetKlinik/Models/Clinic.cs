using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Tek klinik üzerinden çalışıyorum, bilgileri ve çalışma saatleri burada
public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    [Display(Name = "Adres")]
    public string? Address { get; set; }

    [Phone]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly OpeningTime { get; set; } = new(9, 0);

    [Display(Name = "Kapanış Saati")]
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    [Display(Name = "Pazar Açık mı?")]
    public bool OpenOnSunday { get; set; }
}

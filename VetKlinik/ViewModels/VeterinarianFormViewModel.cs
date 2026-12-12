using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Hekim ekleme/düzenleme formu: hekim bilgileri + giriş hesabı + uzmanlık ve hizmet seçimleri
public class VeterinarianFormViewModel
{
    public int Id { get; set; }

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

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-postası")]
    public string Email { get; set; } = string.Empty;

    // Eklerken zorunlu, düzenlerken boş bırakılırsa şifre değişmez
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Password { get; set; }

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SelectedSpecialtyIds { get; set; } = new();

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = new();

    // Formda listelenecek seçenekler
    public List<Specialty> AllSpecialties { get; set; } = new();
    public List<Service> AllServices { get; set; } = new();

    public bool IsNew => Id == 0;
}

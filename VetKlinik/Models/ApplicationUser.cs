using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// Identity kullanıcısına ad ve soyad ekledim
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(50)]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    public string FullName => $"{FirstName} {LastName}";

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
}

using System.ComponentModel.DataAnnotations;
using System.Reflection;
using VetKlinik.Models;

namespace VetKlinik.Infrastructure;

public static class DisplayHelpers
{
    // Doğum tarihinden "2 yaş 3 ay" gibi bir metin üretir
    public static string AgeText(this Pet pet)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var months = (today.Year - pet.BirthDate.Year) * 12 + today.Month - pet.BirthDate.Month;
        if (today.Day < pet.BirthDate.Day) months--;
        if (months < 0) months = 0;

        var years = months / 12;
        var rest = months % 12;
        if (years == 0) return $"{rest} aylık";
        return rest == 0 ? $"{years} yaş" : $"{years} yaş {rest} ay";
    }

    // Enum'daki [Display(Name)] değerini döner (ör. Pending -> Bekliyor)
    public static string DisplayName(this Enum value) =>
        value.GetType().GetMember(value.ToString()).FirstOrDefault()
            ?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();

    public static string BadgeClass(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "text-bg-warning",
        AppointmentStatus.Approved => "text-bg-success",
        AppointmentStatus.Rejected => "text-bg-danger",
        AppointmentStatus.Completed => "text-bg-primary",
        _ => "text-bg-secondary"
    };
}

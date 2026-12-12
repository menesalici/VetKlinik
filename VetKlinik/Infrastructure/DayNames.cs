using System.Globalization;

namespace VetKlinik.Infrastructure;

// Gün isimlerini Türkçe göstermek ve haftayı Pazartesi'den başlatmak için yardımcı metotlar
public static class DayNames
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static string ToTurkish(this DayOfWeek day) => Tr.DateTimeFormat.GetDayName(day);

    // Pazartesi = 0 ... Pazar = 6
    public static int WeekOrder(this DayOfWeek day) => ((int)day + 6) % 7;

    public static IEnumerable<DayOfWeek> Week =>
        Enum.GetValues<DayOfWeek>().OrderBy(d => d.WeekOrder());
}

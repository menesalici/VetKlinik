using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Uygulama ilk açıldığında roller, admin hesabı ve örnek veriler oluşturuluyor
public static class DbSeeder
{
    private const string DemoPassword = "sau";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.MigrateAsync();

        foreach (var role in new[] { Roles.Admin, Roles.Veterinarian, Roles.Member })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await CreateUserAsync(userManager, "b251200300@sakarya.edu.tr", "Muzaffer Enes", "Alıcıoğlu", Roles.Admin);

        if (!await db.Clinics.AnyAsync())
        {
            db.Clinics.Add(new Clinic
            {
                Name = "Patiler Veteriner Kliniği",
                Address = "Serdivan / Sakarya",
                Phone = "0264 000 00 00",
                OpeningTime = new TimeOnly(9, 0),
                ClosingTime = new TimeOnly(18, 0)
            });
            await db.SaveChangesAsync();
        }

        if (await db.Services.AnyAsync())
            return; // örnek veriler daha önce eklenmiş

        var muayene = new Service { Name = "Genel Muayene", DurationMinutes = 30, Price = 750, Description = "Genel sağlık kontrolü" };
        var asi = new Service { Name = "Aşı Uygulaması", DurationMinutes = 15, Price = 500, Description = "Karma, kuduz, iç-dış parazit vb." };
        var kisir = new Service { Name = "Kısırlaştırma", DurationMinutes = 120, Price = 6000, Description = "Kedi ve köpeklerde kısırlaştırma operasyonu" };
        var dis = new Service { Name = "Diş Temizliği", DurationMinutes = 60, Price = 2500, Description = "Diş taşı temizliği" };
        var tiras = new Service { Name = "Tıraş ve Bakım", DurationMinutes = 45, Price = 900, Description = "Tıraş, tırnak kesimi, banyo" };
        var egzotik = new Service { Name = "Egzotik Hayvan Muayenesi", DurationMinutes = 40, Price = 1000, Description = "Kuş, sürüngen ve kemirgenler" };
        db.Services.AddRange(muayene, asi, kisir, dis, tiras, egzotik);

        var kucuk = new Specialty { Name = "Küçük Hayvan" };
        var egz = new Specialty { Name = "Egzotik Hayvan" };
        var cerrahi = new Specialty { Name = "Cerrahi" };
        var derma = new Specialty { Name = "Dermatoloji" };
        db.Specialties.AddRange(kucuk, egz, cerrahi, derma);

        var vet1User = await CreateUserAsync(userManager, "ayse.yilmaz@vetklinik.com", "Ayşe", "Yılmaz", Roles.Veterinarian);
        var vet2User = await CreateUserAsync(userManager, "mehmet.kaya@vetklinik.com", "Mehmet", "Kaya", Roles.Veterinarian);
        var vet3User = await CreateUserAsync(userManager, "zeynep.demir@vetklinik.com", "Zeynep", "Demir", Roles.Veterinarian);

        var vet1 = new Veterinarian
        {
            FirstName = "Ayşe", LastName = "Yılmaz", UserId = vet1User.Id, Phone = "0555 111 11 11",
            Specialties = { kucuk, derma },
            Services = { muayene, asi, tiras },
            Availabilities = WeekdayHours(new TimeOnly(9, 0), new TimeOnly(17, 0))
        };
        var vet2 = new Veterinarian
        {
            FirstName = "Mehmet", LastName = "Kaya", UserId = vet2User.Id, Phone = "0555 222 22 22",
            Specialties = { kucuk, cerrahi },
            Services = { muayene, asi, kisir, dis },
            Availabilities = WeekdayHours(new TimeOnly(10, 0), new TimeOnly(18, 0))
        };
        var vet3 = new Veterinarian
        {
            FirstName = "Zeynep", LastName = "Demir", UserId = vet3User.Id, Phone = "0555 333 33 33",
            Specialties = { egz },
            Services = { muayene, egzotik, asi },
            Availabilities =
            {
                new VetAvailability { DayOfWeek = DayOfWeek.Tuesday, StartTime = new(9, 0), EndTime = new(13, 0) },
                new VetAvailability { DayOfWeek = DayOfWeek.Thursday, StartTime = new(9, 0), EndTime = new(13, 0) },
                new VetAvailability { DayOfWeek = DayOfWeek.Saturday, StartTime = new(10, 0), EndTime = new(16, 0) }
            }
        };
        db.Veterinarians.AddRange(vet1, vet2, vet3);

        // Örnek üye ve hayvanları
        var member = await CreateUserAsync(userManager, "uye@vetklinik.com", "Ali", "Veli", Roles.Member);
        var today = DateOnly.FromDateTime(DateTime.Today);

        var pamuk = new Pet
        {
            OwnerId = member.Id, Name = "Pamuk", Species = "Kedi", Breed = "Van Kedisi",
            BirthDate = today.AddYears(-2).AddMonths(-3), Weight = 4.2m,
            Vaccinations =
            {
                new Vaccination { VaccineName = "Karma Aşı (FVRCP)", DateGiven = today.AddMonths(-11), NextDueDate = today.AddDays(20) },
                new Vaccination { VaccineName = "Kuduz", DateGiven = today.AddMonths(-6), NextDueDate = today.AddMonths(6) },
                new Vaccination { VaccineName = "İç Parazit", DateGiven = today.AddMonths(-2), NextDueDate = today.AddMonths(1) }
            }
        };
        var karabas = new Pet
        {
            OwnerId = member.Id, Name = "Karabaş", Species = "Köpek", Breed = "Kangal",
            BirthDate = today.AddYears(-4), Weight = 48.5m,
            Vaccinations =
            {
                new Vaccination { VaccineName = "Karma Aşı (DHPPi+L)", DateGiven = today.AddMonths(-3), NextDueDate = today.AddMonths(9) },
                new Vaccination { VaccineName = "Kuduz", DateGiven = today.AddMonths(-13), NextDueDate = today.AddMonths(-1), Notes = "Tekrar dozu gecikti" }
            }
        };
        db.Pets.AddRange(pamuk, karabas);

        await db.SaveChangesAsync();
    }

    private static List<VetAvailability> WeekdayHours(TimeOnly start, TimeOnly end) =>
        new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday }
            .Select(d => new VetAvailability { DayOfWeek = d, StartTime = start, EndTime = end })
            .ToList();

    private static async Task<ApplicationUser> CreateUserAsync(UserManager<ApplicationUser> userManager,
        string email, string firstName, string lastName, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email, Email = email, EmailConfirmed = true,
                FirstName = firstName, LastName = lastName
            };
            var result = await userManager.CreateAsync(user, DemoPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }
}

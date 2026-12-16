using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Infrastructure;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// MCP araçları. Hepsi web sayfaları ve REST API'nin kullandığı servis katmanını çağırıyor,
// kural ayrıca yazılmadı. Kimlik "Bearer" anahtarından geliyor (McpTokenAuthenticationHandler).
// Admin hesabıyla bile isAdmin=false geçiyorum: MCP her zaman sadece giriş yapan üyenin verisini döndürür.
[McpServerToolType]
public class VetKlinikTools(
    ApplicationDbContext db,
    PetService petService,
    AppointmentService appointmentService,
    IHttpContextAccessor httpContextAccessor)
{
    private ClaimsPrincipal User => httpContextAccessor.HttpContext?.User
        ?? throw new McpException("Oturum bilgisi bulunamadı.");

    private string UserId => User.GetUserId();

    [McpServerTool(Name = "hizmetler", ReadOnly = true)]
    [Description("Klinikte randevu alınabilecek aktif hizmetleri süre ve fiyatlarıyla listeler.")]
    public async Task<List<ServiceDto>> Services()
    {
        var services = await db.Services.Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync();
        return services.Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price)).ToList();
    }

    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Giriş yapan üyenin kayıtlı evcil hayvanlarını listeler.")]
    public async Task<List<PetDto>> MyPets()
    {
        var pets = await petService.VisiblePets(UserId, isAdmin: false)
            .Include(p => p.Owner).OrderBy(p => p.Name).ToListAsync();
        return pets.Select(p => p.ToDto()).ToList();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Üyenin bir evcil hayvanının aşı takvimini döndürür. Her kayıtta durum (Tamamlandı, Planlandı, Yaklaşıyor, Gecikmiş) ve sonraki doza kalan gün bulunur.")]
    public async Task<List<VaccinationDto>> VaccinationSchedule(
        [Description("Evcil hayvanın numarası (hayvanlarim aracından alınır)")] int petId,
        [Description("all: hepsi, past: yapılmış aşılar, upcoming: yaklaşan dozlar, overdue: gecikmiş dozlar")] string filtre = "all",
        [Description("upcoming için kaç gün ileriye bakılacağı (1-365)")] int gun = 30)
    {
        var pet = await petService.FindPetAsync(petId, UserId, isAdmin: false)
            ?? throw new McpException("Evcil hayvan bulunamadı.");

        if (gun is < 1 or > 365)
            throw new McpException("gun değeri 1 ile 365 arasında olmalıdır.");

        var today = DateOnly.FromDateTime(DateTime.Today);
        var query = db.Vaccinations.Where(v => v.PetId == pet.Id);
        query = filtre switch
        {
            "all" => query,
            "past" => query.Where(v => v.DateGiven <= today),
            "upcoming" => query.Where(v => v.NextDueDate >= today && v.NextDueDate <= today.AddDays(gun)),
            "overdue" => query.Where(v => v.NextDueDate < today),
            _ => throw new McpException("filtre değeri all, past, upcoming veya overdue olmalıdır.")
        };

        var list = await query.OrderBy(v => v.NextDueDate).ThenByDescending(v => v.DateGiven).ToListAsync();
        return list.Select(v => v.ToDto(today)).ToList();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen gün ve hizmet için boş saati olan hekimleri ve boş başlangıç saatlerini döndürür.")]
    public async Task<List<AvailableVetDto>> AvailableTimes(
        [Description("Hizmet numarası (hizmetler aracından alınır)")] int serviceId,
        [Description("Tarih, yyyy-MM-dd biçiminde (örnek 2026-12-18)")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            throw new McpException("tarih yyyy-MM-dd biçiminde olmalıdır.");

        if (!await db.Services.AnyAsync(s => s.Id == serviceId && s.IsActive))
            throw new McpException("Hizmet bulunamadı.");

        var result = new List<AvailableVetDto>();
        foreach (var vet in await appointmentService.VetsForServiceAsync(serviceId))
        {
            var slots = await appointmentService.AvailableSlotsAsync(vet.Id, serviceId, day);
            if (slots.Count > 0)
                result.Add(new AvailableVetDto(vet.Id, vet.FullName, slots.Select(s => s.ToString("HH:mm")).ToList()));
        }
        return result;
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Üyenin randevularını listeler. Varsayılan olarak sadece bugünden sonraki randevular gelir.")]
    public async Task<List<AppointmentDto>> MyAppointments(
        [Description("true ise geçmiş randevular da listelenir")] bool gecmisDahil = false)
    {
        var query = appointmentService.VisibleAppointments(UserId, isAdmin: false);
        if (!gecmisDahil)
        {
            var today = DateTime.Today;
            query = query.Where(a => a.StartTime >= today);
        }
        var list = await query.OrderBy(a => a.StartTime).ToListAsync();
        return list.Select(a => a.ToDto()).ToList();
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Üyenin evcil hayvanı için randevu oluşturur. Randevu 'Bekliyor' durumunda kaydedilir, hekim veya admin onaylar. Saat çakışması ve çalışma saatleri web formundaki gibi kontrol edilir.")]
    public async Task<AppointmentDto> CreateAppointment(
        [Description("Evcil hayvan numarası")] int petId,
        [Description("Hizmet numarası")] int serviceId,
        [Description("Hekim numarası (uygun_saatler aracından alınır)")] int veterinarianId,
        [Description("Başlangıç zamanı, yyyy-MM-dd HH:mm biçiminde (örnek 2026-12-18 10:30)")] string baslangic,
        [Description("Hekime iletilecek not (isteğe bağlı, en fazla 500 karakter)")] string? not = null)
    {
        if (!User.IsInRole(Roles.Member))
            throw new McpException("Randevuyu sadece üye hesapları oluşturabilir.");

        if (!DateTime.TryParseExact(baslangic, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            throw new McpException("baslangic yyyy-MM-dd HH:mm biçiminde olmalıdır.");

        if (not?.Length > 500)
            throw new McpException("Not en fazla 500 karakter olabilir.");

        var result = await appointmentService.CreateAsync(new AppointmentRequest
        {
            PetId = petId,
            ServiceId = serviceId,
            VeterinarianId = veterinarianId,
            StartTime = start,
            OwnerNote = not
        }, UserId, isAdmin: false);

        if (!result.Succeeded)
            throw new McpException(string.Join(" ", result.Errors.Select(e => e.Message)));

        var created = await appointmentService.FindAsync(result.Appointment!.Id, UserId, isAdmin: false);
        return created!.ToDto();
    }

    [McpServerTool(Name = "randevu_iptal", Destructive = true, Idempotent = true)]
    [Description("Üyenin bekleyen veya onaylanmış, saati henüz gelmemiş bir randevusunu iptal eder.")]
    public async Task<AppointmentDto> CancelAppointment(
        [Description("İptal edilecek randevunun numarası")] int appointmentId)
    {
        var result = await appointmentService.CancelAsync(appointmentId, UserId, isAdmin: false);
        if (!result.Succeeded)
            throw new McpException(string.Join(" ", result.Errors.Select(e => e.Message)));

        var cancelled = await appointmentService.FindAsync(appointmentId, UserId, isAdmin: false);
        return cancelled!.ToDto();
    }
}

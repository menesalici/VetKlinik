using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Randevu kuralları burada toplanıyor: uygun saat hesabı, çakışma kontrolü, oluşturma ve iptal.
// MVC, REST API ve MCP araçları aynı metotları çağırdığı için kural tek yerde kalıyor.
public class AppointmentService(ApplicationDbContext db, PetService petService)
{
    // Saatler 15 dakikalık adımlarla öneriliyor
    public const int SlotStepMinutes = 15;

    // En fazla 60 gün sonrasına randevu alınabiliyor
    public const int MaxDaysAhead = 60;

    // Bekleyen ve onaylı randevular hekimin zamanını doldurur, iptal/red olanlar doldurmaz
    private static readonly AppointmentStatus[] BlockingStatuses =
        [AppointmentStatus.Pending, AppointmentStatus.Approved];

    // Kullanıcının görebileceği randevular: admin hepsini, hekim kendisine gelenleri, üye kendi hayvanlarınınkini
    public IQueryable<Appointment> VisibleAppointments(string userId, bool isAdmin, bool isVet = false)
    {
        var query = db.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
            .AsQueryable();

        if (isAdmin)
            return query;
        if (isVet)
            return query.Where(a => a.Veterinarian!.UserId == userId);
        return query.Where(a => a.Pet!.OwnerId == userId);
    }

    public Task<Appointment?> FindAsync(int id, string userId, bool isAdmin, bool isVet = false) =>
        VisibleAppointments(userId, isAdmin, isVet).FirstOrDefaultAsync(a => a.Id == id);

    // Seçilen hizmeti veren aktif hekimler
    public Task<List<Veterinarian>> VetsForServiceAsync(int serviceId) =>
        db.Veterinarians
            .Where(v => v.IsActive && v.Services.Any(s => s.Id == serviceId && s.IsActive))
            .OrderBy(v => v.FirstName).ThenBy(v => v.LastName)
            .ToListAsync();

    // Hekimin o gün için boş başlangıç saatleri.
    // Hekimin çalışma aralığı hizmet süresine göre 15 dk adımlarla bölünüyor,
    // dolu randevularla çakışan ve geçmişte kalan saatler çıkarılıyor.
    // ignoreAppointmentId: randevu düzenlenirken kendi eski saati dolu sayılmasın diye.
    public async Task<List<DateTime>> AvailableSlotsAsync(int vetId, int serviceId, DateOnly date, int? ignoreAppointmentId = null)
    {
        var slots = new List<DateTime>();

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (date < today || date > today.AddDays(MaxDaysAhead))
            return slots;

        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        var vet = await db.Veterinarians
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == vetId && v.IsActive && v.Services.Any(s => s.Id == serviceId));
        if (service == null || vet == null)
            return slots;

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var busy = await db.Appointments
            .Where(a => a.VeterinarianId == vetId
                        && BlockingStatuses.Contains(a.Status)
                        && a.StartTime < dayEnd && a.EndTime > dayStart
                        && a.Id != ignoreAppointmentId)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync();

        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var now = DateTime.Now;

        foreach (var range in vet.Availabilities.Where(a => a.DayOfWeek == date.DayOfWeek).OrderBy(a => a.StartTime))
        {
            var start = date.ToDateTime(range.StartTime);
            var rangeEnd = date.ToDateTime(range.EndTime);

            for (; start + duration <= rangeEnd; start = start.AddMinutes(SlotStepMinutes))
            {
                var end = start + duration;
                if (start <= now)
                    continue;

                // İki aralık çakışıyor mu: yeniBaşlangıç < eskiBitiş ve yeniBitiş > eskiBaşlangıç
                if (busy.Any(b => start < b.EndTime && end > b.StartTime))
                    continue;

                slots.Add(start);
            }
        }

        return slots;
    }

    // Yeni randevu oluşturur. Kayıt "Bekliyor" durumunda açılır, hekim ya da admin onaylar.
    public async Task<AppointmentResult> CreateAsync(AppointmentRequest request, string userId, bool isAdmin)
    {
        var result = new AppointmentResult();

        // Hayvan kullanıcıya ait değilse "bulunamadı" diyorum, başkasının hayvanı için randevu alınamıyor
        var pet = await petService.FindPetAsync(request.PetId, userId, isAdmin);
        if (pet == null)
        {
            result.NotFound = true;
            result.AddError(nameof(request.PetId), "Evcil hayvan bulunamadı.");
            return result;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var service = await CheckRequestAsync(request, null, result);
        if (!result.Succeeded)
            return result;

        var appointment = new Appointment
        {
            PetId = pet.Id,
            VeterinarianId = request.VeterinarianId,
            ServiceId = service!.Id,
            StartTime = request.StartTime,
            EndTime = request.StartTime.AddMinutes(service.DurationMinutes),
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNote = string.IsNullOrWhiteSpace(request.OwnerNote) ? null : request.OwnerNote.Trim(),
            CreatedAt = DateTime.Now
        };

        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        result.Appointment = appointment;
        return result;
    }

    // Randevunun saatini, hekimini ya da hizmetini değiştirir. Değişiklikten sonra tekrar onay bekler.
    public async Task<AppointmentResult> UpdateAsync(int id, AppointmentRequest request, string userId, bool isAdmin)
    {
        var result = new AppointmentResult();

        var appointment = await FindAsync(id, userId, isAdmin);
        if (appointment == null)
        {
            result.NotFound = true;
            result.AddError("", "Randevu bulunamadı.");
            return result;
        }

        if (!CanChange(appointment))
        {
            result.AddError("", "Sadece ileri tarihli, bekleyen veya onaylı randevular değiştirilebilir.");
            return result;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var service = await CheckRequestAsync(request, appointment, result);
        if (!result.Succeeded)
            return result;

        appointment.VeterinarianId = request.VeterinarianId;
        appointment.ServiceId = service!.Id;
        appointment.StartTime = request.StartTime;
        appointment.EndTime = request.StartTime.AddMinutes(service.DurationMinutes);
        appointment.DurationMinutes = service.DurationMinutes;
        appointment.Price = service.Price;
        appointment.OwnerNote = string.IsNullOrWhiteSpace(request.OwnerNote) ? null : request.OwnerNote.Trim();
        appointment.Status = AppointmentStatus.Pending;
        appointment.RejectReason = null;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        result.Appointment = appointment;
        return result;
    }

    // Üye kendi randevusunu iptal eder. Kayıt silinmiyor, geçmişte görünsün diye durumu değişiyor.
    public async Task<AppointmentResult> CancelAsync(int id, string userId, bool isAdmin)
    {
        var result = new AppointmentResult();

        var appointment = await FindAsync(id, userId, isAdmin);
        if (appointment == null)
        {
            result.NotFound = true;
            result.AddError("", "Randevu bulunamadı.");
            return result;
        }

        if (!CanChange(appointment))
        {
            result.AddError("", "Bu randevu iptal edilemez.");
            return result;
        }

        appointment.Status = AppointmentStatus.Cancelled;
        await db.SaveChangesAsync();

        result.Appointment = appointment;
        return result;
    }

    // ---- Hekim ve admin işlemleri ----
    // Hekim sadece kendisine gelen randevuları, admin hepsini yönetebilir (VisibleAppointments filtresi sayesinde).

    // Bekleyen randevuyu onaylar
    public async Task<AppointmentResult> ApproveAsync(int id, string userId, bool isAdmin, bool isVet)
    {
        var result = await LoadForStaffAsync(id, userId, isAdmin, isVet);
        var appointment = result.Appointment;
        if (appointment == null)
            return result;

        if (appointment.Status != AppointmentStatus.Pending)
            result.AddError("", "Sadece bekleyen randevular onaylanabilir.");
        else if (appointment.StartTime <= DateTime.Now)
            result.AddError("", "Saati geçmiş bir randevu onaylanamaz.");

        if (!result.Succeeded)
            return result;

        appointment.Status = AppointmentStatus.Approved;
        appointment.RejectReason = null;
        await db.SaveChangesAsync();
        return result;
    }

    // Bekleyen ya da onaylı (henüz gerçekleşmemiş) randevuyu red nedeniyle birlikte reddeder
    public async Task<AppointmentResult> RejectAsync(int id, string? reason, string userId, bool isAdmin, bool isVet)
    {
        var result = await LoadForStaffAsync(id, userId, isAdmin, isVet);
        var appointment = result.Appointment;
        if (appointment == null)
            return result;

        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length < 5)
            result.AddError("RejectReason", "Red nedeni en az 5 karakter olmalıdır.");
        else if (reason.Length > 250)
            result.AddError("RejectReason", "Red nedeni en fazla 250 karakter olabilir.");
        else if (!CanChange(appointment))
            result.AddError("", "Sadece ileri tarihli, bekleyen veya onaylı randevular reddedilebilir.");

        if (!result.Succeeded)
            return result;

        appointment.Status = AppointmentStatus.Rejected;
        appointment.RejectReason = reason;
        await db.SaveChangesAsync();
        return result;
    }

    // Muayene yapıldıktan sonra randevuyu tamamlar ve muayene notunu yazar.
    // Tamamlanmış randevunun notu sonradan düzeltilebilir.
    public async Task<AppointmentResult> CompleteAsync(int id, string? examNote, string userId, bool isAdmin, bool isVet)
    {
        var result = await LoadForStaffAsync(id, userId, isAdmin, isVet);
        var appointment = result.Appointment;
        if (appointment == null)
            return result;

        examNote = examNote?.Trim();
        if (string.IsNullOrEmpty(examNote) || examNote.Length < 5)
            result.AddError("ExamNote", "Muayene notu en az 5 karakter olmalıdır.");
        else if (examNote.Length > 2000)
            result.AddError("ExamNote", "Muayene notu en fazla 2000 karakter olabilir.");
        else if (appointment.Status != AppointmentStatus.Approved && appointment.Status != AppointmentStatus.Completed)
            result.AddError("", "Sadece onaylı randevular tamamlanabilir.");
        else if (appointment.StartTime > DateTime.Now)
            result.AddError("", "Randevu saati gelmeden muayene tamamlanamaz.");

        if (!result.Succeeded)
            return result;

        appointment.Status = AppointmentStatus.Completed;
        appointment.ExamNote = examNote;
        await db.SaveChangesAsync();
        return result;
    }

    private async Task<AppointmentResult> LoadForStaffAsync(int id, string userId, bool isAdmin, bool isVet)
    {
        var result = new AppointmentResult();
        if (!isAdmin && !isVet)
        {
            result.NotFound = true;
            result.AddError("", "Randevu bulunamadı.");
            return result;
        }

        result.Appointment = await FindAsync(id, userId, isAdmin, isVet);
        if (result.Appointment == null)
        {
            result.NotFound = true;
            result.AddError("", "Randevu bulunamadı.");
        }
        return result;
    }

    public static bool CanChange(Appointment appointment) =>
        BlockingStatuses.Contains(appointment.Status) && appointment.StartTime > DateTime.Now;

    // Oluşturma ve güncellemede ortak kontroller. Hata varsa result'a ekliyor.
    private async Task<Service?> CheckRequestAsync(AppointmentRequest request, Appointment? current, AppointmentResult result)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == request.ServiceId);
        // Mevcut randevunun hizmeti sonradan pasif olduysa saat değişikliğine yine izin veriyorum
        if (service == null || (!service.IsActive && service.Id != current?.ServiceId))
        {
            result.AddError(nameof(request.ServiceId), "Seçilen hizmet bulunamadı.");
            return null;
        }

        var vet = await db.Veterinarians
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId && v.IsActive);
        if (vet == null)
        {
            result.AddError(nameof(request.VeterinarianId), "Seçilen hekim bulunamadı.");
            return null;
        }
        if (vet.Services.All(s => s.Id != service.Id))
        {
            result.AddError(nameof(request.VeterinarianId), $"{vet.FullName} bu hizmeti vermiyor.");
            return null;
        }

        var start = request.StartTime;
        var end = start.AddMinutes(service.DurationMinutes);

        if (start <= DateTime.Now)
        {
            result.AddError(nameof(request.StartTime), "Geçmiş bir saate randevu alınamaz.");
            return null;
        }
        if (start.Date > DateTime.Today.AddDays(MaxDaysAhead))
        {
            result.AddError(nameof(request.StartTime), $"En fazla {MaxDaysAhead} gün sonrasına randevu alınabilir.");
            return null;
        }

        // Başlangıç ve bitiş hekimin o günkü çalışma aralıklarından birinin içinde olmalı
        var day = start.DayOfWeek;
        var startTime = TimeOnly.FromDateTime(start);
        var endTime = TimeOnly.FromDateTime(end);
        var inWorkingHours = end.Date == start.Date && await db.VetAvailabilities.AnyAsync(a =>
            a.VeterinarianId == vet.Id && a.DayOfWeek == day && a.StartTime <= startTime && a.EndTime >= endTime);
        if (!inWorkingHours)
        {
            result.AddError(nameof(request.StartTime), "Seçilen saat hekimin çalışma saatleri dışında.");
            return null;
        }

        // Hekimin aynı saatte başka bir bekleyen/onaylı randevusu var mı
        var currentId = current?.Id;
        var vetBusy = await db.Appointments.AnyAsync(a =>
            a.VeterinarianId == vet.Id && a.Id != currentId &&
            BlockingStatuses.Contains(a.Status) &&
            start < a.EndTime && end > a.StartTime);
        if (vetBusy)
        {
            result.AddError(nameof(request.StartTime), "Hekimin bu saatte başka bir randevusu var. Lütfen başka bir saat seçin.");
            return null;
        }

        // Aynı hayvan aynı anda iki yerde olamaz
        var petId = current?.PetId ?? request.PetId;
        var petBusy = await db.Appointments.AnyAsync(a =>
            a.PetId == petId && a.Id != currentId &&
            BlockingStatuses.Contains(a.Status) &&
            start < a.EndTime && end > a.StartTime);
        if (petBusy)
        {
            result.AddError(nameof(request.StartTime), "Bu hayvanın aynı saatte başka bir randevusu var.");
            return null;
        }

        return service;
    }
}

// Randevu oluşturma/güncelleme için gelen veri (MVC formu, API ve MCP aynı nesneyi dolduruyor)
public class AppointmentRequest
{
    public int PetId { get; set; }
    public int ServiceId { get; set; }
    public int VeterinarianId { get; set; }
    public DateTime StartTime { get; set; }
    public string? OwnerNote { get; set; }
}

public class AppointmentResult
{
    public Appointment? Appointment { get; set; }
    public bool NotFound { get; set; }
    public List<(string Field, string Message)> Errors { get; } = [];
    public bool Succeeded => Errors.Count == 0;

    public void AddError(string field, string message) => Errors.Add((field, message));
}

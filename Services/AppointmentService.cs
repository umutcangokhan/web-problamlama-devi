using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>
/// Randevu oluşturma, uygun saat bulma, hizmet süresi dahil çakışma kontrolü ve onay/muayene notu işlemlerini
/// tek merkezde yöneten servis sınıfı. MVC, REST API ve MCP sunucusu bu servisi ortak kullanır.
/// </summary>
public class AppointmentService : IAppointmentService
{
    private readonly ApplicationDbContext _context;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<VeterinarianAvailableSlotsDto>> GetAvailableSlotsAsync(
        int clinicServiceId,
        DateOnly date,
        int? veterinarianId = null)
    {
        var service = await _context.ClinicServices
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == clinicServiceId && s.IsActive);

        if (service == null)
        {
            return new List<VeterinarianAvailableSlotsDto>();
        }

        // 1) Klinik o gün açık mı?
        var clinicHour = await _context.ClinicWorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.DayOfWeek == date.DayOfWeek);

        if (clinicHour == null || clinicHour.IsClosed)
        {
            return new List<VeterinarianAvailableSlotsDto>();
        }

        // 2) Bu hizmeti verebilen aktif veteriner hekimleri ve o günkü müsaitliklerini getir
        var vetsQuery = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Availabilities)
            .Where(v => v.IsActive && v.VeterinarianServices.Any(vs => vs.ClinicServiceId == clinicServiceId));

        if (veterinarianId.HasValue)
        {
            vetsQuery = vetsQuery.Where(v => v.Id == veterinarianId.Value);
        }

        var vets = await vetsQuery.OrderBy(v => v.FullName).ToListAsync();
        if (vets.Count == 0)
        {
            return new List<VeterinarianAvailableSlotsDto>();
        }

        // 3) O günkü aktif (Reddedildi ve İptalEdildi dışındaki) randevuları tek sorguda çek
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.ToDateTime(TimeOnly.MaxValue);
        var vetIds = vets.Select(v => v.Id).ToList();

        var existingAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a => vetIds.Contains(a.VeterinarianId)
                        && a.StartTime >= dayStart
                        && a.StartTime <= dayEnd
                        && a.Status != AppointmentStatus.Reddedildi
                        && a.Status != AppointmentStatus.IptalEdildi)
            .Select(a => new { a.VeterinarianId, a.StartTime, a.EndTime })
            .ToListAsync();

        var now = DateTime.Now;
        var results = new List<VeterinarianAvailableSlotsDto>();

        foreach (var vet in vets)
        {
            var dayAvailabilities = vet.Availabilities
                .Where(a => a.IsAvailable && a.DayOfWeek == date.DayOfWeek)
                .OrderBy(a => a.StartTime)
                .ToList();

            if (dayAvailabilities.Count == 0)
            {
                continue;
            }

            var vetExisting = existingAppointments
                .Where(a => a.VeterinarianId == vet.Id)
                .ToList();

            var availableTimes = new List<string>();

            foreach (var avail in dayAvailabilities)
            {
                // Klinik saati ile hekim müsaitlik saatinin kesişimini al
                var effectiveStart = avail.StartTime > clinicHour.OpenTime ? avail.StartTime : clinicHour.OpenTime;
                var effectiveEnd = avail.EndTime < clinicHour.CloseTime ? avail.EndTime : clinicHour.CloseTime;

                if (effectiveStart >= effectiveEnd)
                {
                    continue;
                }

                var cursor = date.ToDateTime(effectiveStart);
                var windowEnd = date.ToDateTime(effectiveEnd);

                // 30 dakikalık adımlarla aday başlangıç saatlerini tara (hizmet süresi pencere içine sığmalı)
                while (cursor.AddMinutes(service.DurationMinutes) <= windowEnd)
                {
                    var candidateEnd = cursor.AddMinutes(service.DurationMinutes);

                    bool isFuture = cursor > now;
                    // Çakışma formülü: MevcutBaşlangıç < AdayBitiş && MevcutBitiş > AdayBaşlangıç
                    bool hasConflict = vetExisting.Any(e => e.StartTime < candidateEnd && e.EndTime > cursor);

                    if (isFuture && !hasConflict)
                    {
                        var formatted = cursor.ToString("HH:mm");
                        if (!availableTimes.Contains(formatted))
                        {
                            availableTimes.Add(formatted);
                        }
                    }

                    cursor = cursor.AddMinutes(30);
                }
            }

            if (availableTimes.Count > 0)
            {
                results.Add(new VeterinarianAvailableSlotsDto
                {
                    VeterinarianId = vet.Id,
                    VeterinarianName = vet.FullName,
                    Specialties = vet.Specialties,
                    ServiceId = service.Id,
                    ServiceName = service.Name,
                    DurationMinutes = service.DurationMinutes,
                    Price = service.Price,
                    Date = date,
                    AvailableTimes = availableTimes
                });
            }
        }

        return results;
    }

    public async Task<string?> ValidateSlotAsync(
        CreateAppointmentRequestDto request,
        string currentUserId,
        bool isAdmin = false,
        int? excludeAppointmentId = null)
    {
        // 1) Evcil hayvan ve sahiplik (IDOR) kontrolü
        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.PetId);

        if (pet == null)
        {
            return "Seçilen evcil hayvan bulunamadı.";
        }

        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return "Yalnızca kendi evcil hayvanınız için randevu işlemi yapabilirsiniz.";
        }

        // 2) Hizmet kontrolü
        var service = await _context.ClinicServices
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.ClinicServiceId && s.IsActive);

        if (service == null)
        {
            return "Seçilen hizmet bulunamadı veya şu an aktif değil.";
        }

        // 3) Veteriner hekim ve hizmeti verebilme yetkisi kontrolü
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .AsSplitQuery()
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId && v.IsActive);

        if (vet == null)
        {
            return "Seçilen veteriner hekim bulunamadı veya aktif görevde değil.";
        }

        bool offersService = vet.VeterinarianServices.Any(vs => vs.ClinicServiceId == service.Id);
        if (!offersService)
        {
            return $"{vet.FullName}, '{service.Name}' hizmetini vermemektedir. Lütfen uygun bir hekim seçiniz.";
        }

        // 4) Geçmiş tarih kontrolü (Yeni randevularda)
        if (!excludeAppointmentId.HasValue && request.StartTime <= DateTime.Now)
        {
            return "Geçmiş bir tarih veya saat için randevu oluşturulamaz.";
        }

        var requestedStart = request.StartTime;
        var requestedEnd = requestedStart.AddMinutes(service.DurationMinutes);

        if (requestedStart.Date != requestedEnd.Date)
        {
            return "Randevu başlangıç ve bitiş zamanı aynı gün içerisinde olmalıdır.";
        }

        var dayName = ClinicCatalogService.GetTurkishDayName(requestedStart.DayOfWeek);

        // 5) Klinik çalışma saati kontrolü
        var clinicHour = await _context.ClinicWorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.DayOfWeek == requestedStart.DayOfWeek);

        if (clinicHour == null || clinicHour.IsClosed)
        {
            return $"Klinik {dayName} günleri kapalıdır.";
        }

        var clinicOpenDt = requestedStart.Date.Add(clinicHour.OpenTime.ToTimeSpan());
        var clinicCloseDt = requestedStart.Date.Add(clinicHour.CloseTime.ToTimeSpan());

        if (requestedStart < clinicOpenDt || requestedEnd > clinicCloseDt)
        {
            return $"Randevu aralığı ({requestedStart:HH:mm} - {requestedEnd:HH:mm}), kliniğin {dayName} çalışma saatleri ({clinicHour.OpenTime:HH:mm} - {clinicHour.CloseTime:HH:mm}) dışındadır.";
        }

        // 6) Hekim müsaitlik saati kontrolü (Hizmet süresi dahil!)
        var dayAvailabilities = vet.Availabilities
            .Where(a => a.IsAvailable && a.DayOfWeek == requestedStart.DayOfWeek)
            .ToList();

        if (dayAvailabilities.Count == 0)
        {
            return $"{vet.FullName}, {dayName} günleri hizmet vermemektedir.";
        }

        bool fitsVetAvailability = dayAvailabilities.Any(a =>
        {
            var availStart = requestedStart.Date.Add(a.StartTime.ToTimeSpan());
            var availEnd = requestedStart.Date.Add(a.EndTime.ToTimeSpan());
            return requestedStart >= availStart && requestedEnd <= availEnd;
        });

        if (!fitsVetAvailability)
        {
            var windowsText = string.Join(", ", dayAvailabilities.Select(a => $"{a.StartTime:HH:mm}-{a.EndTime:HH:mm}"));
            return $"{vet.FullName}, {dayName} günü seçilen saat aralığında ({requestedStart:HH:mm} - {requestedEnd:HH:mm}, {service.DurationMinutes} dk hizmet süresi dahil) müsait değildir. Hekimin müsaitlik saatleri: {windowsText}.";
        }

        // 7) Hekimin mevcut randevularıyla çakışma kontrolü (Hizmet süresi dahil!)
        var vetConflictQuery = _context.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianId == vet.Id
                        && a.Status != AppointmentStatus.Reddedildi
                        && a.Status != AppointmentStatus.IptalEdildi
                        && a.StartTime < requestedEnd
                        && a.EndTime > requestedStart);

        if (excludeAppointmentId.HasValue)
        {
            vetConflictQuery = vetConflictQuery.Where(a => a.Id != excludeAppointmentId.Value);
        }

        var vetConflict = await vetConflictQuery.FirstOrDefaultAsync();
        if (vetConflict != null)
        {
            return $"Randevu çakışması: {vet.FullName} hekiminin {vetConflict.StartTime:HH:mm} - {vetConflict.EndTime:HH:mm} saatleri arasında başka bir randevusu bulunmaktadır ('{service.Name}' hizmeti {service.DurationMinutes} dk sürdüğü için {requestedStart:HH:mm} - {requestedEnd:HH:mm} aralığını gerektirir).";
        }

        // 8) Aynı evcil hayvanın aynı saatte başka randevusu var mı?
        var petConflictQuery = _context.Appointments
            .AsNoTracking()
            .Where(a => a.PetId == pet.Id
                        && a.Status != AppointmentStatus.Reddedildi
                        && a.Status != AppointmentStatus.IptalEdildi
                        && a.StartTime < requestedEnd
                        && a.EndTime > requestedStart);

        if (excludeAppointmentId.HasValue)
        {
            petConflictQuery = petConflictQuery.Where(a => a.Id != excludeAppointmentId.Value);
        }

        var petConflict = await petConflictQuery.FirstOrDefaultAsync();
        if (petConflict != null)
        {
            return $"'{pet.Name}' için {petConflict.StartTime:HH:mm} - {petConflict.EndTime:HH:mm} saatleri arasında zaten aktif bir randevu bulunmaktadır.";
        }

        return null; // Tüm kontrollerden başarıyla geçti!
    }

    public async Task<AppointmentResultDto> CreateAppointmentAsync(
        CreateAppointmentRequestDto request,
        string currentUserId,
        bool isAdmin = false)
    {
        var validationError = await ValidateSlotAsync(request, currentUserId, isAdmin);
        if (validationError != null)
        {
            return AppointmentResultDto.Fail(validationError);
        }

        var service = await _context.ClinicServices.FirstAsync(s => s.Id == request.ClinicServiceId);

        var appointment = new Appointment
        {
            PetId = request.PetId,
            VeterinarianId = request.VeterinarianId,
            ClinicServiceId = request.ClinicServiceId,
            StartTime = request.StartTime,
            EndTime = request.StartTime.AddMinutes(service.DurationMinutes),
            DurationMinutes = service.DurationMinutes,
            Fee = service.Price,
            Status = AppointmentStatus.Bekliyor, // Şartname gereği "Bekliyor" durumunda oluşur
            CustomerNotes = request.CustomerNotes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var dto = await GetAppointmentDtoByIdAsync(appointment.Id);
        return AppointmentResultDto.Ok(dto!);
    }

    public async Task<AppointmentResultDto> UpdateStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        string currentUserId,
        bool isAdmin,
        bool isVeterinarian,
        string? examinationNotes = null)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null)
        {
            return AppointmentResultDto.Fail("Randevu bulunamadı.");
        }

        // Yetki kontrolleri:
        // - Admin tüm durumları güncelleyebilir.
        // - Veteriner yalnızca KENDİSİNE atanan randevuları onaylayabilir, reddedebilir veya tamamlayıp muayene notu girebilir.
        // - Hayvan sahibi (Üye) yalnızca KENDİ randevusunu İptal Edildi durumuna çekebilir.
        if (!isAdmin)
        {
            if (isVeterinarian)
            {
                if (appointment.Veterinarian?.ApplicationUserId != currentUserId)
                {
                    return AppointmentResultDto.Fail("Yalnızca kendinize atanmış randevular üzerinde işlem yapabilirsiniz.");
                }

                if (newStatus is not (AppointmentStatus.Onaylandi or AppointmentStatus.Reddedildi or AppointmentStatus.Tamamlandi))
                {
                    return AppointmentResultDto.Fail("Veteriner hekim yalnızca onaylama, reddetme veya muayene tamamlama işlemi yapabilir.");
                }
            }
            else
            {
                if (appointment.Pet?.OwnerId != currentUserId)
                {
                    return AppointmentResultDto.Fail("Başka bir üyeye ait randevu üzerinde işlem yapamazsınız.");
                }

                if (newStatus != AppointmentStatus.IptalEdildi)
                {
                    return AppointmentResultDto.Fail("Hayvan sahipleri yalnızca randevu iptal işlemi yapabilir.");
                }

                if (appointment.Status == AppointmentStatus.Tamamlandi)
                {
                    return AppointmentResultDto.Fail("Tamamlanmış bir randevu iptal edilemez.");
                }
            }
        }

        appointment.Status = newStatus;

        if (!string.IsNullOrWhiteSpace(examinationNotes))
        {
            appointment.ExaminationNotes = examinationNotes.Trim();
        }

        await _context.SaveChangesAsync();

        var dto = await GetAppointmentDtoByIdAsync(appointment.Id);
        return AppointmentResultDto.Ok(dto!);
    }

    public async Task<List<AppointmentDto>> GetAppointmentsForUserAsync(
        string currentUserId,
        bool isAdmin,
        bool isVeterinarian)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .AsQueryable();

        if (!isAdmin)
        {
            if (isVeterinarian)
            {
                query = query.Where(a => a.Veterinarian != null && a.Veterinarian.ApplicationUserId == currentUserId);
            }
            else
            {
                query = query.Where(a => a.Pet != null && a.Pet.OwnerId == currentUserId);
            }
        }

        var list = await query
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();

        return list.Select(MapToDto).ToList();
    }

    private async Task<AppointmentDto?> GetAppointmentDtoByIdAsync(int id)
    {
        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .FirstOrDefaultAsync(a => a.Id == id);

        return appointment == null ? null : MapToDto(appointment);
    }

    private static AppointmentDto MapToDto(Appointment a) => new()
    {
        Id = a.Id,
        PetId = a.PetId,
        PetName = a.Pet?.Name ?? string.Empty,
        OwnerId = a.Pet?.OwnerId ?? string.Empty,
        OwnerName = a.Pet?.Owner?.FullName ?? string.Empty,
        VeterinarianId = a.VeterinarianId,
        VeterinarianName = a.Veterinarian?.FullName ?? string.Empty,
        ClinicServiceId = a.ClinicServiceId,
        ServiceName = a.ClinicService?.Name ?? string.Empty,
        StartTime = a.StartTime,
        EndTime = a.EndTime,
        DurationMinutes = a.DurationMinutes,
        Fee = a.Fee,
        Status = a.Status.ToString(),
        CustomerNotes = a.CustomerNotes,
        ExaminationNotes = a.ExaminationNotes
    };
}

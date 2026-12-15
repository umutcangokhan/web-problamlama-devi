using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>
/// Veteriner listeleme/filtreleme, hizmet listeleme ve LINQ tabanlı ciro raporlama servisi.
/// MVC sayfaları, REST API ve MCP araçları tarafından ortak kullanılır.
/// </summary>
public class ClinicCatalogService : IClinicCatalogService
{
    private readonly ApplicationDbContext _context;

    public ClinicCatalogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<VeterinarianDto>> GetVeterinariansAsync(
        string? specialtyFilter = null,
        int? serviceIdFilter = null,
        bool onlyActive = true)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .AsSplitQuery()
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicService)
            .Include(v => v.Availabilities)
            .AsQueryable();

        if (onlyActive)
        {
            query = query.Where(v => v.IsActive);
        }

        // Uzmanlık alanına göre LINQ filtreleme (büyük/küçük harf duyarsız)
        if (!string.IsNullOrWhiteSpace(specialtyFilter))
        {
            var term = specialtyFilter.Trim().ToLower();
            query = query.Where(v => v.Specialties.ToLower().Contains(term));
        }

        // Seçilen hizmeti verebilen hekimlere göre LINQ filtreleme
        if (serviceIdFilter.HasValue)
        {
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ClinicServiceId == serviceIdFilter.Value));
        }

        var vets = await query
            .OrderBy(v => v.FullName)
            .ToListAsync();

        return vets.Select(v => new VeterinarianDto
        {
            Id = v.Id,
            FullName = v.FullName,
            Specialties = v.Specialties,
            Phone = v.Phone,
            Biography = v.Biography,
            IsActive = v.IsActive,
            Services = v.VeterinarianServices
                .Where(vs => vs.ClinicService.IsActive)
                .Select(vs => new ServiceSummaryDto
                {
                    Id = vs.ClinicService.Id,
                    Name = vs.ClinicService.Name,
                    DurationMinutes = vs.ClinicService.DurationMinutes,
                    Price = vs.ClinicService.Price
                })
                .OrderBy(s => s.Name)
                .ToList(),
            Availabilities = v.Availabilities
                .Where(a => a.IsAvailable)
                .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new AvailabilitySummaryDto
                {
                    DayName = GetTurkishDayName(a.DayOfWeek),
                    StartTime = a.StartTime.ToString("HH:mm"),
                    EndTime = a.EndTime.ToString("HH:mm")
                })
                .ToList()
        }).ToList();
    }

    public async Task<List<ServiceSummaryDto>> GetActiveServicesAsync()
    {
        return await _context.ClinicServices
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new ServiceSummaryDto
            {
                Id = s.Id,
                Name = s.Name,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price
            })
            .ToListAsync();
    }

    public async Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync(
        DateTime? startDate = null,
        DateTime? endDate = null)
    {
        var services = await _context.ClinicServices
            .AsNoTracking()
            .ToListAsync();

        var appointmentsQuery = _context.Appointments
            .AsNoTracking()
            .AsQueryable();

        if (startDate.HasValue)
        {
            appointmentsQuery = appointmentsQuery.Where(a => a.StartTime >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            appointmentsQuery = appointmentsQuery.Where(a => a.StartTime <= endDate.Value);
        }

        var appointments = await appointmentsQuery
            .Select(a => new { a.ClinicServiceId, a.Status, a.Fee })
            .ToListAsync();

        // LINQ ile hizmet bazında randevu sayıları ve onaylanan/tamamlanan ciro hesabı
        var report = services
            .Select(service =>
            {
                var serviceApps = appointments.Where(a => a.ClinicServiceId == service.Id).ToList();
                var revenueApps = serviceApps
                    .Where(a => a.Status is AppointmentStatus.Onaylandi or AppointmentStatus.Tamamlandi)
                    .ToList();

                return new ServiceRevenueReportDto
                {
                    ServiceId = service.Id,
                    ServiceName = service.Name,
                    CurrentUnitPrice = service.Price,
                    TotalAppointmentCount = serviceApps.Count,
                    ApprovedOrCompletedCount = revenueApps.Count,
                    PendingCount = serviceApps.Count(a => a.Status == AppointmentStatus.Bekliyor),
                    TotalRevenue = revenueApps.Sum(a => a.Fee)
                };
            })
            .OrderByDescending(r => r.TotalRevenue)
            .ThenByDescending(r => r.TotalAppointmentCount)
            .ToList();

        return report;
    }

    public static string GetTurkishDayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => day.ToString()
    };
}

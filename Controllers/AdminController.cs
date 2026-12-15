using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>
/// Yalnızca Admin rolündeki kullanıcının erişebildiği yönetim paneli ve LINQ ciro raporlama ekranı.
/// </summary>
[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IClinicCatalogService _catalogService;
    private readonly IAppointmentService _appointmentService;

    public AdminController(
        ApplicationDbContext context,
        IClinicCatalogService catalogService,
        IAppointmentService appointmentService)
    {
        _context = context;
        _catalogService = catalogService;
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate)
    {
        DateTime? effectiveEnd = endDate?.Date.AddDays(1).AddTicks(-1);
        var revenueReport = await _catalogService.GetServiceRevenueReportAsync(startDate, effectiveEnd);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var allAppointments = await _appointmentService.GetAppointmentsForUserAsync(userId, isAdmin: true, isVeterinarian: false);

        var vm = new AdminDashboardViewModel
        {
            TotalPetCount = await _context.Pets.CountAsync(),
            ActiveVetCount = await _context.Veterinarians.CountAsync(v => v.IsActive),
            ActiveServiceCount = await _context.ClinicServices.CountAsync(s => s.IsActive),
            PendingAppointmentCount = allAppointments.Count(a => a.Status == nameof(AppointmentStatus.Bekliyor)),
            TotalAppointmentCount = allAppointments.Count,
            TotalRevenue = revenueReport.Sum(r => r.TotalRevenue),
            StartDate = startDate,
            EndDate = endDate,
            RevenueByService = revenueReport,
            RecentPendingAppointments = allAppointments
                .Where(a => a.Status == nameof(AppointmentStatus.Bekliyor))
                .OrderBy(a => a.StartTime)
                .Take(5)
                .ToList()
        };

        return View(vm);
    }
}

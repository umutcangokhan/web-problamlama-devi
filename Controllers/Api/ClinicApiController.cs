using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

/// <summary>
/// Ortak servis katmanını (IClinicCatalogService, IVaccinationService, IAppointmentService) kullanan,
/// Entity yerine DTO döndüren ve standart HTTP durum kodlarını (200, 201, 400, 401, 403, 404) uygulayan REST API Controller.
/// </summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
public class ClinicApiController : ControllerBase
{
    private readonly IClinicCatalogService _catalogService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IAppointmentService _appointmentService;
    private readonly ApplicationDbContext _context;

    public ClinicApiController(
        IClinicCatalogService catalogService,
        IVaccinationService vaccinationService,
        IAppointmentService appointmentService,
        ApplicationDbContext context)
    {
        _catalogService = catalogService;
        _vaccinationService = vaccinationService;
        _appointmentService = appointmentService;
        _context = context;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);
    private bool IsVet => User.IsInRole(AppRoles.Veteriner);

    /// <summary>
    /// 1) Tüm aktif veteriner hekimleri listeler; isteğe bağlı uzmanlık ve hizmet ID'sine göre LINQ ile filtreler.
    /// Örnek: GET /api/veterinarians?specialty=cerrahi&serviceId=1
    /// </summary>
    [HttpGet("veterinarians")]
    [ProducesResponseType(typeof(List<VeterinarianDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinarianDto>>> GetVeterinarians(
        [FromQuery] string? specialty = null,
        [FromQuery] int? serviceId = null)
    {
        var list = await _catalogService.GetVeterinariansAsync(specialty, serviceId, onlyActive: true);
        return Ok(list); // 200 OK
    }

    /// <summary>
    /// Tek bir veteriner hekimin DTO detayını döner; yoksa 404 NotFound döner.
    /// Örnek: GET /api/veterinarians/1
    /// </summary>
    [HttpGet("veterinarians/{id:int}")]
    [ProducesResponseType(typeof(VeterinarianDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VeterinarianDto>> GetVeterinarianById(int id)
    {
        var all = await _catalogService.GetVeterinariansAsync(onlyActive: false);
        var vet = all.FirstOrDefault(v => v.Id == id);

        if (vet == null)
        {
            return NotFound(new { message = $"ID={id} olan veteriner hekim bulunamadı." }); // 404 NotFound
        }

        return Ok(vet); // 200 OK
    }

    /// <summary>
    /// 2) Belirli bir tarihte, seçilen hizmet için uygun (müsait) hekimleri ve boş saatleri döner.
    /// Örnek: GET /api/veterinarians/available?serviceId=1&date=2026-12-16
    /// </summary>
    [HttpGet("veterinarians/available")]
    [ProducesResponseType(typeof(List<VeterinarianAvailableSlotsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<VeterinarianAvailableSlotsDto>>> GetAvailableVeterinarians(
        [FromQuery] int serviceId,
        [FromQuery] string? date)
    {
        if (serviceId <= 0 || string.IsNullOrWhiteSpace(date) || !DateOnly.TryParse(date, out var parsedDate))
        {
            return BadRequest(new
            {
                message = "Geçerli bir 'serviceId' ve 'YYYY-MM-DD' formatında 'date' sorgu parametresi gönderilmelidir."
            }); // 400 BadRequest
        }

        bool serviceExists = await _context.ClinicServices
            .AsNoTracking()
            .AnyAsync(s => s.Id == serviceId && s.IsActive);

        if (!serviceExists)
        {
            return NotFound(new { message = $"ID={serviceId} olan aktif bir hizmet bulunamadı." }); // 404 NotFound
        }

        var available = await _appointmentService.GetAvailableSlotsAsync(serviceId, parsedDate);
        return Ok(available); // 200 OK
    }

    /// <summary>
    /// 3) Bir evcil hayvanın geçmiş aşı kayıtlarını ve yaklaşan aşı takvimini döner (Yetki/IDOR korumalı).
    /// Örnek: GET /api/pets/1/vaccinations
    /// </summary>
    [HttpGet("pets/{petId:int}/vaccinations")]
    [Authorize]
    [ProducesResponseType(typeof(PetVaccinationScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PetVaccinationScheduleDto>> GetPetVaccinations(int petId)
    {
        var petOwner = await _context.Pets
            .AsNoTracking()
            .Where(p => p.Id == petId)
            .Select(p => new { p.Id, p.OwnerId })
            .FirstOrDefaultAsync();

        if (petOwner == null)
        {
            return NotFound(new { message = $"ID={petId} olan evcil hayvan bulunamadı." }); // 404 NotFound
        }

        bool canAccessAll = IsAdmin || IsVet;
        if (!canAccessAll && petOwner.OwnerId != CurrentUserId)
        {
            return Forbid(); // 403 Forbidden (Başkasının hayvanına erişim engeli)
        }

        var schedule = await _vaccinationService.GetScheduleByPetIdAsync(petId, CurrentUserId, canAccessAll);
        return Ok(schedule); // 200 OK
    }

    /// <summary>
    /// 4) Hizmet türüne göre randevu sayısı ve toplam ciro raporunu LINQ ile döner (Admin yetkili).
    /// Örnek: GET /api/reports/service-revenue?startDate=2026-12-01&endDate=2026-12-31
    /// </summary>
    [HttpGet("reports/service-revenue")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(List<ServiceRevenueReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<ServiceRevenueReportDto>>> GetServiceRevenueReport(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
        {
            return BadRequest(new { message = "Başlangıç tarihi bitiş tarihinden büyük olamaz." }); // 400 BadRequest
        }

        DateTime? effectiveEnd = endDate?.Date.AddDays(1).AddTicks(-1);
        var report = await _catalogService.GetServiceRevenueReportAsync(startDate, effectiveEnd);
        return Ok(report); // 200 OK
    }

    /// <summary>
    /// 5) REST API üzerinden çakışma ve müsaitlik kontrolü yaparak yeni randevu oluşturur (201 Created / 400 BadRequest).
    /// Örnek: POST /api/appointments
    /// </summary>
    [HttpPost("appointments")]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AppointmentDto>> CreateAppointment([FromBody] CreateAppointmentRequestDto request)
    {
        var result = await _appointmentService.CreateAppointmentAsync(request, CurrentUserId, IsAdmin);

        if (!result.Success || result.Appointment == null)
        {
            return BadRequest(new { message = result.ErrorMessage }); // 400 BadRequest
        }

        return StatusCode(StatusCodes.Status201Created, result.Appointment); // 201 Created
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>
/// Randevu sisteminin Tam CRUD işlemlerini, uygun saat sorgulamasını, onay/red mekanizmasını,
/// muayene notu girişini ve rol/sahiplik (IDOR) yetki kontrollerini yönetir.
/// İş kuralları için ortak IAppointmentService katmanını kullanır.
/// </summary>
[Authorize]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(
        ApplicationDbContext context,
        IAppointmentService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);
    private bool IsVet => User.IsInRole(AppRoles.Veteriner);

    // READ (Listeleme - Rol bazlı filtrelenmiş)
    [HttpGet]
    public async Task<IActionResult> Index(string? statusFilter = null)
    {
        var list = await _appointmentService.GetAppointmentsForUserAsync(CurrentUserId, IsAdmin, IsVet);

        if (!string.IsNullOrWhiteSpace(statusFilter))
        {
            list = list.Where(a => a.Status.Equals(statusFilter, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        ViewBag.StatusFilter = statusFilter;
        return View(list);
    }

    // READ (Detay + Onay/Red + Muayene Notu Ekranı)
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        // IDOR Koruması: Üye başkasının randevusunu, Veteriner başka hekimin randevusunu göremez!
        if (!CanViewAppointment(appointment))
        {
            return Forbid();
        }

        return View(appointment);
    }

    // AJAX Yardımcısı: Seçilen hizmet ve tarihe göre uygun hekim ve boş saatleri JSON döner
    [HttpGet]
    public async Task<IActionResult> AvailableSlots(int serviceId, string date)
    {
        if (!DateOnly.TryParse(date, out var parsedDate))
        {
            return BadRequest(new { message = "Geçersiz tarih formatı." });
        }

        var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, parsedDate);
        return Json(slots);
    }

    // CREATE (Form)
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Create(int? petId = null)
    {
        var pets = await GetAllowedPetsSelectListAsync();
        if (pets.Count == 0)
        {
            TempData["ErrorMessage"] = "Randevu alabilmek için önce sisteme en az bir evcil hayvan kaydetmelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        var defaultDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        while (defaultDate.DayOfWeek == DayOfWeek.Sunday)
        {
            defaultDate = defaultDate.AddDays(1);
        }

        var vm = new AppointmentFormViewModel
        {
            PetId = petId ?? int.Parse(pets[0].Value),
            AppointmentDate = defaultDate,
            AppointmentTime = new TimeOnly(10, 0),
            Pets = pets,
            Services = await GetServicesSelectListAsync(),
            Veterinarians = await GetVeterinariansSelectListAsync()
        };

        return View(vm);
    }

    // CREATE (Kaydet - Çakışma ve Müsaitlik Kontrollü)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        await PopulateDropdownsAsync(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var startDateTime = model.AppointmentDate.ToDateTime(model.AppointmentTime);

        var request = new CreateAppointmentRequestDto
        {
            PetId = model.PetId,
            ClinicServiceId = model.ClinicServiceId,
            VeterinarianId = model.VeterinarianId,
            StartTime = startDateTime,
            CustomerNotes = model.CustomerNotes
        };

        // Ortak servis katmanı üzerinden tüm müsaitlik ve çakışma kontrolleri yapılır
        var result = await _appointmentService.CreateAppointmentAsync(request, CurrentUserId, IsAdmin);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Randevunuz 'Bekliyor' durumunda oluşturuldu. Veteriner veya yönetici onayından sonra kesinleşecektir.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (Form)
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        // IDOR Koruması
        if (!IsAdmin && appointment.Pet?.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        if (!IsAdmin && appointment.Status != AppointmentStatus.Bekliyor)
        {
            TempData["ErrorMessage"] = "Yalnızca 'Bekliyor' durumundaki randevularınızı düzenleyebilirsiniz.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = new AppointmentFormViewModel
        {
            Id = appointment.Id,
            PetId = appointment.PetId,
            ClinicServiceId = appointment.ClinicServiceId,
            VeterinarianId = appointment.VeterinarianId,
            AppointmentDate = DateOnly.FromDateTime(appointment.StartTime),
            AppointmentTime = TimeOnly.FromDateTime(appointment.StartTime),
            CustomerNotes = appointment.CustomerNotes
        };

        await PopulateDropdownsAsync(vm);
        return View(vm);
    }

    // UPDATE (Kaydet - Çakışma Kontrollü)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Edit(int id, AppointmentFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        if (!IsAdmin && appointment.Pet?.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        if (!IsAdmin && appointment.Status != AppointmentStatus.Bekliyor)
        {
            TempData["ErrorMessage"] = "Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdownsAsync(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var startDateTime = model.AppointmentDate.ToDateTime(model.AppointmentTime);
        var request = new CreateAppointmentRequestDto
        {
            PetId = model.PetId,
            ClinicServiceId = model.ClinicServiceId,
            VeterinarianId = model.VeterinarianId,
            StartTime = startDateTime,
            CustomerNotes = model.CustomerNotes
        };

        // Kendi mevcut satırını hariç tutarak (excludeAppointmentId) çakışma kontrolü yap
        var validationError = await _appointmentService.ValidateSlotAsync(request, CurrentUserId, IsAdmin, excludeAppointmentId: id);
        if (validationError != null)
        {
            ModelState.AddModelError(string.Empty, validationError);
            return View(model);
        }

        var service = await _context.ClinicServices.FirstAsync(s => s.Id == model.ClinicServiceId);

        appointment.PetId = model.PetId;
        appointment.ClinicServiceId = model.ClinicServiceId;
        appointment.VeterinarianId = model.VeterinarianId;
        appointment.StartTime = startDateTime;
        appointment.EndTime = startDateTime.AddMinutes(service.DurationMinutes);
        appointment.DurationMinutes = service.DurationMinutes;
        appointment.Fee = service.Price;
        appointment.CustomerNotes = model.CustomerNotes?.Trim();

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Randevu bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ONAYLA (Admin veya İlgili Veteriner)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    public async Task<IActionResult> Approve(int id)
    {
        var res = await _appointmentService.UpdateStatusAsync(id, AppointmentStatus.Onaylandi, CurrentUserId, IsAdmin, IsVet);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] =
            res.Success ? "Randevu onaylandı." : res.ErrorMessage;

        return RedirectToAction(nameof(Details), new { id });
    }

    // REDDET (Admin veya İlgili Veteriner)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    public async Task<IActionResult> Reject(int id)
    {
        var res = await _appointmentService.UpdateStatusAsync(id, AppointmentStatus.Reddedildi, CurrentUserId, IsAdmin, IsVet);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] =
            res.Success ? "Randevu reddedildi." : res.ErrorMessage;

        return RedirectToAction(nameof(Details), new { id });
    }

    // MUAYENEYİ TAMAMLA VE NOT GİR (Admin veya İlgili Veteriner)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    public async Task<IActionResult> Complete(CompleteAppointmentViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.ExaminationNotes))
        {
            TempData["ErrorMessage"] = "Muayeneyi tamamlamak için muayene notu girmelisiniz.";
            return RedirectToAction(nameof(Details), new { id = model.AppointmentId });
        }

        var res = await _appointmentService.UpdateStatusAsync(
            model.AppointmentId,
            AppointmentStatus.Tamamlandi,
            CurrentUserId,
            IsAdmin,
            IsVet,
            model.ExaminationNotes);

        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] =
            res.Success ? "Randevu tamamlandı olarak işaretlendi ve muayene notu kaydedildi." : res.ErrorMessage;

        return RedirectToAction(nameof(Details), new { id = model.AppointmentId });
    }

    // İPTAL ET (Üye kendi randevusunu veya Admin)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var res = await _appointmentService.UpdateStatusAsync(id, AppointmentStatus.IptalEdildi, CurrentUserId, IsAdmin, IsVet);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] =
            res.Success ? "Randevu iptal edildi." : res.ErrorMessage;

        return RedirectToAction(nameof(Index));
    }

    // DELETE (Onay Ekranı)
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        if (!IsAdmin && appointment.Pet?.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        return View(appointment);
    }

    // DELETE (Onaylandı)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null)
        {
            return NotFound();
        }

        if (!IsAdmin && appointment.Pet?.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        if (!IsAdmin && appointment.Status == AppointmentStatus.Tamamlandi)
        {
            TempData["ErrorMessage"] = "Tamamlanmış muayene kayıtları silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Randevu kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private bool CanViewAppointment(Appointment appointment)
    {
        if (IsAdmin)
        {
            return true;
        }

        if (IsVet)
        {
            return appointment.Veterinarian?.ApplicationUserId == CurrentUserId;
        }

        return appointment.Pet?.OwnerId == CurrentUserId;
    }

    private async Task PopulateDropdownsAsync(AppointmentFormViewModel vm)
    {
        vm.Pets = await GetAllowedPetsSelectListAsync();
        vm.Services = await GetServicesSelectListAsync();
        vm.Veterinarians = await GetVeterinariansSelectListAsync();
    }

    private async Task<List<SelectListItem>> GetAllowedPetsSelectListAsync()
    {
        var query = _context.Pets.AsNoTracking().Include(p => p.Owner).AsQueryable();
        if (!IsAdmin)
        {
            query = query.Where(p => p.OwnerId == CurrentUserId);
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = IsAdmin && p.Owner != null
                    ? $"{p.Name} ({p.Species} - Sahibi: {p.Owner.FullName})"
                    : $"{p.Name} ({p.Species} - {p.Breed})"
            })
            .ToListAsync();
    }

    private async Task<List<SelectListItem>> GetServicesSelectListAsync()
    {
        var list = await _context.ClinicServices
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync();

        return list.Select(s => new SelectListItem
        {
            Value = s.Id.ToString(),
            Text = $"{s.Name} ({s.DurationMinutes} dk - {s.Price:N2} ₺)"
        }).ToList();
    }

    private async Task<List<SelectListItem>> GetVeterinariansSelectListAsync()
    {
        var list = await _context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive)
            .OrderBy(v => v.FullName)
            .ToListAsync();

        return list.Select(v => new SelectListItem
        {
            Value = v.Id.ToString(),
            Text = $"{v.FullName} ({v.Specialties})"
        }).ToList();
    }
}

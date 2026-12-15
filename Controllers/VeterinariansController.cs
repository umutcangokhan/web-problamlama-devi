using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>
/// Veteriner hekimlerin tanımlanması (Tam CRUD), uzmanlık/hizmet eşleştirmesi ve
/// haftalık müsaitlik saatlerinin yönetimini sağlayan Admin Controller.
/// </summary>
[Authorize(Roles = AppRoles.Admin)]
public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinariansController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // READ (Listeleme)
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vets = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicService)
            .Include(v => v.Availabilities)
            .OrderBy(v => v.FullName)
            .ToListAsync();

        return View(vets);
    }

    // READ (Detay)
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicService)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
        {
            return NotFound();
        }

        return View(vet);
    }

    // CREATE (Form)
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new VeterinarianFormViewModel
        {
            IsActive = true,
            SeedDefaultAvailability = true,
            AvailableServices = await _context.ClinicServices.AsNoTracking().OrderBy(s => s.Name).ToListAsync()
        };
        return View(vm);
    }

    // CREATE (Kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        model.AvailableServices = await _context.ClinicServices.AsNoTracking().OrderBy(s => s.Name).ToListAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? linkedUserId = null;

        // Eğer hekim için giriş e-postası girildiyse Veteriner rolünde kullanıcı hesabı oluştur
        if (!string.IsNullOrWhiteSpace(model.LoginEmail))
        {
            if (string.IsNullOrWhiteSpace(model.LoginPassword))
            {
                ModelState.AddModelError(nameof(model.LoginPassword), "Giriş e-postası belirtildiğinde şifre alanı zorunludur.");
                return View(model);
            }

            var existingUser = await _userManager.FindByEmailAsync(model.LoginEmail.Trim());
            if (existingUser != null)
            {
                ModelState.AddModelError(nameof(model.LoginEmail), "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten mevcut.");
                return View(model);
            }

            var vetUser = new ApplicationUser
            {
                UserName = model.LoginEmail.Trim(),
                Email = model.LoginEmail.Trim(),
                EmailConfirmed = true,
                FullName = model.FullName.Trim(),
                PhoneNumber = model.Phone?.Trim(),
                McpApiKey = "mcp-vet-" + Guid.NewGuid().ToString("N")[..16]
            };

            var createResult = await _userManager.CreateAsync(vetUser, model.LoginPassword);
            if (!createResult.Succeeded)
            {
                foreach (var err in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, err.Description);
                }
                return View(model);
            }

            await _userManager.AddToRoleAsync(vetUser, AppRoles.Veteriner);
            linkedUserId = vetUser.Id;
        }

        var vet = new Veterinarian
        {
            ApplicationUserId = linkedUserId,
            FullName = model.FullName.Trim(),
            Specialties = model.Specialties.Trim(),
            Phone = model.Phone?.Trim(),
            Biography = model.Biography?.Trim(),
            IsActive = model.IsActive
        };

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        // Seçilen hizmetleri çoka-çok ara tabloya kaydet
        if (model.SelectedServiceIds.Count > 0)
        {
            foreach (var serviceId in model.SelectedServiceIds.Distinct())
            {
                _context.VeterinarianServices.Add(new VeterinarianService
                {
                    VeterinarianId = vet.Id,
                    ClinicServiceId = serviceId
                });
            }
        }

        // İsteğe bağlı hafta içi 09:00-17:00 varsayılan müsaitlik ekle
        if (model.SeedDefaultAvailability)
        {
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                {
                    VeterinarianId = vet.Id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0),
                    IsAvailable = true
                });
            }
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{vet.FullName}' sisteme eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (Form)
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
        {
            return NotFound();
        }

        var vm = new VeterinarianFormViewModel
        {
            Id = vet.Id,
            FullName = vet.FullName,
            Specialties = vet.Specialties,
            Phone = vet.Phone,
            Biography = vet.Biography,
            IsActive = vet.IsActive,
            LoginEmail = vet.User?.Email,
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ClinicServiceId).ToList(),
            AvailableServices = await _context.ClinicServices.AsNoTracking().OrderBy(s => s.Name).ToListAsync()
        };

        return View(vm);
    }

    // UPDATE (Kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        model.AvailableServices = await _context.ClinicServices.AsNoTracking().OrderBy(s => s.Name).ToListAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
        {
            return NotFound();
        }

        // Hekimin henüz giriş hesabı yoksa ve formda e-posta + şifre girildiyse yeni hesap bağla
        if (vet.ApplicationUserId == null && !string.IsNullOrWhiteSpace(model.LoginEmail))
        {
            if (string.IsNullOrWhiteSpace(model.LoginPassword))
            {
                ModelState.AddModelError(nameof(model.LoginPassword), "Yeni giriş hesabı oluşturmak için şifre giriniz.");
                return View(model);
            }

            var existingUser = await _userManager.FindByEmailAsync(model.LoginEmail.Trim());
            if (existingUser != null)
            {
                ModelState.AddModelError(nameof(model.LoginEmail), "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten mevcut.");
                return View(model);
            }

            var vetUser = new ApplicationUser
            {
                UserName = model.LoginEmail.Trim(),
                Email = model.LoginEmail.Trim(),
                EmailConfirmed = true,
                FullName = model.FullName.Trim(),
                McpApiKey = "mcp-vet-" + Guid.NewGuid().ToString("N")[..16]
            };

            var createRes = await _userManager.CreateAsync(vetUser, model.LoginPassword);
            if (!createRes.Succeeded)
            {
                foreach (var err in createRes.Errors)
                {
                    ModelState.AddModelError(string.Empty, err.Description);
                }
                return View(model);
            }

            await _userManager.AddToRoleAsync(vetUser, AppRoles.Veteriner);
            vet.ApplicationUserId = vetUser.Id;
        }

        vet.FullName = model.FullName.Trim();
        vet.Specialties = model.Specialties.Trim();
        vet.Phone = model.Phone?.Trim();
        vet.Biography = model.Biography?.Trim();
        vet.IsActive = model.IsActive;

        // Çoka-Çok hizmet eşleştirmelerini güncelle
        _context.VeterinarianServices.RemoveRange(vet.VeterinarianServices);
        foreach (var serviceId in model.SelectedServiceIds.Distinct())
        {
            _context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ClinicServiceId = serviceId
            });
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{vet.FullName}' bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // MÜSAİTLİK SAATLERİ YÖNETİMİ
    [HttpGet]
    public async Task<IActionResult> Availabilities(int id)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
        {
            return NotFound();
        }

        var vm = new VeterinarianAvailabilityPageViewModel
        {
            VeterinarianId = vet.Id,
            VeterinarianName = vet.FullName,
            ExistingAvailabilities = vet.Availabilities
                .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(VeterinarianAvailabilityPageViewModel model)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == model.VeterinarianId);

        if (vet == null)
        {
            return NotFound();
        }

        if (model.NewStartTime >= model.NewEndTime)
        {
            TempData["ErrorMessage"] = "Başlangıç saati bitiş saatinden küçük olmalıdır.";
            return RedirectToAction(nameof(Availabilities), new { id = vet.Id });
        }

        // Aynı gün çakışan müsaitlik aralığı var mı kontrol et
        bool overlaps = vet.Availabilities.Any(a =>
            a.DayOfWeek == model.NewDayOfWeek &&
            a.StartTime < model.NewEndTime &&
            a.EndTime > model.NewStartTime);

        if (overlaps)
        {
            var dayName = ClinicCatalogService.GetTurkishDayName(model.NewDayOfWeek);
            TempData["ErrorMessage"] = $"{dayName} günü için bu saatlerle çakışan bir müsaitlik kaydı zaten mevcut.";
            return RedirectToAction(nameof(Availabilities), new { id = vet.Id });
        }

        _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
        {
            VeterinarianId = vet.Id,
            DayOfWeek = model.NewDayOfWeek,
            StartTime = model.NewStartTime,
            EndTime = model.NewEndTime,
            IsAvailable = true
        });

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Yeni müsaitlik aralığı eklendi.";
        return RedirectToAction(nameof(Availabilities), new { id = vet.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int availabilityId, int veterinarianId)
    {
        var slot = await _context.VeterinarianAvailabilities
            .FirstOrDefaultAsync(a => a.Id == availabilityId && a.VeterinarianId == veterinarianId);

        if (slot != null)
        {
            _context.VeterinarianAvailabilities.Remove(slot);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Müsaitlik kaydı silindi.";
        }

        return RedirectToAction(nameof(Availabilities), new { id = veterinarianId });
    }

    // DELETE (Onay Ekranı)
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null)
        {
            return NotFound();
        }

        ViewBag.HasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinarianId == id);
        return View(vet);
    }

    // DELETE (Onaylandı)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _context.Veterinarians.FindAsync(id);
        if (vet == null)
        {
            return NotFound();
        }

        bool hasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinarianId == id);
        if (hasAppointments)
        {
            vet.IsActive = false;
            await _context.SaveChangesAsync();
            TempData["ErrorMessage"] = $"'{vet.FullName}' hekimine ait randevu kayıtları bulunduğu için tamamen silinmedi, pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{vet.FullName}' sistemden silindi.";
        return RedirectToAction(nameof(Index));
    }
}

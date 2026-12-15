using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>
/// Kliniğin haftalık çalışma gün ve saatlerini düzenleyen Admin Controller.
/// </summary>
[Authorize(Roles = AppRoles.Admin)]
public class ClinicHoursController : Controller
{
    private readonly ApplicationDbContext _context;

    public ClinicHoursController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var hours = await _context.ClinicWorkingHours.ToListAsync();
        var ordered = hours
            .OrderBy(h => h.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)h.DayOfWeek)
            .ToList();

        return View(new ClinicWorkingHoursFormViewModel { Days = ordered });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ClinicWorkingHoursFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Açık olan günlerde açılış saati kapanış saatinden önce olmalıdır
        foreach (var day in model.Days)
        {
            if (!day.IsClosed && day.OpenTime >= day.CloseTime)
            {
                var dayName = ClinicCatalogService.GetTurkishDayName(day.DayOfWeek);
                ModelState.AddModelError(string.Empty, $"{dayName} günü için açılış saati kapanış saatinden küçük olmalıdır.");
                return View(model);
            }
        }

        foreach (var item in model.Days)
        {
            var entity = await _context.ClinicWorkingHours.FindAsync(item.Id);
            if (entity != null)
            {
                entity.OpenTime = item.OpenTime;
                entity.CloseTime = item.CloseTime;
                entity.IsClosed = item.IsClosed;
            }
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Klinik çalışma saatleri başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}

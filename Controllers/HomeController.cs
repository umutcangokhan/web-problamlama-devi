using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>
/// Herkese açık ana sayfa: Kliniğin sunduğu hizmetleri, veteriner hekim kadrosunu ve çalışma saatlerini gösterir.
/// </summary>
public class HomeController : Controller
{
    private readonly IClinicCatalogService _catalogService;
    private readonly ApplicationDbContext _context;

    public HomeController(
        IClinicCatalogService catalogService,
        ApplicationDbContext context)
    {
        _catalogService = catalogService;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var services = await _catalogService.GetActiveServicesAsync();
        var vets = await _catalogService.GetVeterinariansAsync(onlyActive: true);
        var rawHours = await _context.ClinicWorkingHours.AsNoTracking().ToListAsync();

        // Pazartesi (1) -> Pazar (0 -> 7) sırasıyla gösterim
        var orderedHours = rawHours
            .OrderBy(h => h.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)h.DayOfWeek)
            .ToList();

        var vm = new HomeIndexViewModel
        {
            Services = services,
            Veterinarians = vets,
            WorkingHours = orderedHours
        };

        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

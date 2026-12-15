using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

/// <summary>
/// Kliniğin sunduğu hizmetler (Muayene, Aşı, Kısırlaştırma vb.) için Tam CRUD işlemlerini yöneten Admin Controller.
/// </summary>
[Authorize(Roles = AppRoles.Admin)]
public class ClinicServicesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ClinicServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // READ (Listeleme)
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var services = await _context.ClinicServices
            .AsNoTracking()
            .Include(s => s.VeterinarianServices)
            .OrderBy(s => s.Name)
            .ToListAsync();

        return View(services);
    }

    // READ (Detay)
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var service = await _context.ClinicServices
            .AsNoTracking()
            .Include(s => s.VeterinarianServices)
                .ThenInclude(vs => vs.Veterinarian)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service == null)
        {
            return NotFound();
        }

        return View(service);
    }

    // CREATE (Form)
    [HttpGet]
    public IActionResult Create()
    {
        return View(new ClinicService { DurationMinutes = 30, IsActive = true });
    }

    // CREATE (Kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicService model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.Name = model.Name.Trim();
        model.Description = model.Description?.Trim();

        _context.ClinicServices.Add(model);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{model.Name}' hizmeti başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (Form)
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _context.ClinicServices.FindAsync(id);
        if (service == null)
        {
            return NotFound();
        }

        return View(service);
    }

    // UPDATE (Kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicService model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existing = await _context.ClinicServices.FindAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        existing.Name = model.Name.Trim();
        existing.Description = model.Description?.Trim();
        existing.DurationMinutes = model.DurationMinutes;
        existing.Price = model.Price;
        existing.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{existing.Name}' hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE (Onay Ekranı)
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _context.ClinicServices
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service == null)
        {
            return NotFound();
        }

        ViewBag.HasAppointments = await _context.Appointments.AnyAsync(a => a.ClinicServiceId == id);
        return View(service);
    }

    // DELETE (Onaylandı)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await _context.ClinicServices.FindAsync(id);
        if (service == null)
        {
            return NotFound();
        }

        bool hasAppointments = await _context.Appointments.AnyAsync(a => a.ClinicServiceId == id);
        if (hasAppointments)
        {
            service.IsActive = false;
            await _context.SaveChangesAsync();
            TempData["ErrorMessage"] = $"'{service.Name}' hizmetine ait geçmiş randevular bulunduğu için kayıt silinmedi, bunun yerine pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        _context.ClinicServices.Remove(service);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{service.Name}' hizmeti sistemden silindi.";
        return RedirectToAction(nameof(Index));
    }
}

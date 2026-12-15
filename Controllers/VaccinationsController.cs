using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

/// <summary>
/// Evcil hayvanların aşı kayıtları için Tam CRUD işlemlerini ve sahiplik (IDOR) kontrollerini yönetir.
/// </summary>
[Authorize]
public class VaccinationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public VaccinationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool CanAccessAll => User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Veteriner);

    // READ (Listeleme)
    [HttpGet]
    public async Task<IActionResult> Index(int? petId = null)
    {
        var query = _context.VaccinationRecords
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p!.Owner)
            .AsQueryable();

        // Üye yalnızca kendi evcil hayvanlarının aşı kayıtlarını görür
        if (!CanAccessAll)
        {
            query = query.Where(v => v.Pet != null && v.Pet.OwnerId == CurrentUserId);
        }

        if (petId.HasValue)
        {
            query = query.Where(v => v.PetId == petId.Value);
        }

        var records = await query
            .OrderBy(v => v.NextDoseDate == null)
            .ThenBy(v => v.NextDoseDate)
            .ThenByDescending(v => v.AdministeredDate)
            .ToListAsync();

        return View(records);
    }

    // READ (Detay)
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var record = await _context.VaccinationRecords
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p!.Owner)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        // IDOR Koruması
        if (!CanAccessAll && record.Pet?.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        return View(record);
    }

    // CREATE (Form)
    [HttpGet]
    public async Task<IActionResult> Create(int? petId = null)
    {
        var pets = await GetAllowedPetSelectListAsync();
        if (pets.Count == 0)
        {
            TempData["ErrorMessage"] = "Aşı kaydı ekleyebilmek için önce bir evcil hayvan kaydetmelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        var vm = new VaccinationFormViewModel
        {
            PetId = petId ?? int.Parse(pets[0].Value),
            Pets = pets
        };

        return View(vm);
    }

    // CREATE (Kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        model.Pets = await GetAllowedPetSelectListAsync();

        if (model.NextDoseDate.HasValue && model.NextDoseDate.Value <= model.AdministeredDate)
        {
            ModelState.AddModelError(nameof(model.NextDoseDate), "Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == model.PetId);
        if (pet == null)
        {
            return NotFound();
        }

        // POST Tampering / IDOR Koruması: Üye başka bir üyenin hayvanına aşı ekleyemez
        if (!CanAccessAll && pet.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        var entity = new VaccinationRecord
        {
            PetId = model.PetId,
            VaccineName = model.VaccineName.Trim(),
            AdministeredDate = model.AdministeredDate,
            NextDoseDate = model.NextDoseDate,
            Notes = model.Notes?.Trim()
        };

        _context.VaccinationRecords.Add(entity);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{pet.Name}' için '{entity.VaccineName}' aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (Form)
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var record = await _context.VaccinationRecords
            .AsNoTracking()
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        if (!CanAccessAll && record.Pet?.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        var vm = new VaccinationFormViewModel
        {
            Id = record.Id,
            PetId = record.PetId,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDoseDate = record.NextDoseDate,
            Notes = record.Notes,
            Pets = await GetAllowedPetSelectListAsync()
        };

        return View(vm);
    }

    // UPDATE (Kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var record = await _context.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        if (!CanAccessAll && record.Pet?.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        model.Pets = await GetAllowedPetSelectListAsync();

        if (model.NextDoseDate.HasValue && model.NextDoseDate.Value <= model.AdministeredDate)
        {
            ModelState.AddModelError(nameof(model.NextDoseDate), "Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var targetPet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == model.PetId);
        if (targetPet == null)
        {
            return NotFound();
        }

        if (!CanAccessAll && targetPet.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        record.PetId = model.PetId;
        record.VaccineName = model.VaccineName.Trim();
        record.AdministeredDate = model.AdministeredDate;
        record.NextDoseDate = model.NextDoseDate;
        record.Notes = model.Notes?.Trim();

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE (Onay Ekranı)
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await _context.VaccinationRecords
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p!.Owner)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        if (!CanAccessAll && record.Pet?.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        return View(record);
    }

    // DELETE (Onaylandı)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await _context.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record == null)
        {
            return NotFound();
        }

        if (!CanAccessAll && record.Pet?.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        _context.VaccinationRecords.Remove(record);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> GetAllowedPetSelectListAsync()
    {
        var query = _context.Pets.AsNoTracking().Include(p => p.Owner).AsQueryable();
        if (!CanAccessAll)
        {
            query = query.Where(p => p.OwnerId == CurrentUserId);
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = CanAccessAll && p.Owner != null
                    ? $"{p.Name} ({p.Species} - Sahibi: {p.Owner.FullName})"
                    : $"{p.Name} ({p.Species} - {p.Breed})"
            })
            .ToListAsync();
    }
}

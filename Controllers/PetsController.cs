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
/// Evcil hayvanların Tam CRUD işlemlerini, fotoğraf yüklemesini ve sahiplik (IDOR) yetki kontrollerini yönetir.
/// Bir üye URL'den ID değiştirerek başka bir üyenin hayvanını göremez, düzenleyemez veya silemez (403 Forbid döner).
/// </summary>
[Authorize]
public class PetsController : Controller
{
    private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];
    private const long MaxPhotoBytes = 5 * 1024 * 1024; // 5 MB

    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _env;

    public PetsController(ApplicationDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private bool IsAdmin => User.IsInRole(AppRoles.Admin);
    private bool IsVet => User.IsInRole(AppRoles.Veteriner);

    // READ (Listeleme)
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var query = _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccinationRecords)
            .AsQueryable();

        // Admin tüm hayvanları, Üye ise YALNIZCA kendi hayvanlarını görür
        if (!IsAdmin && !IsVet)
        {
            query = query.Where(p => p.OwnerId == CurrentUserId);
        }

        var pets = await query.OrderBy(p => p.Name).ToListAsync();
        return View(pets);
    }

    // READ (Detay + Aşı Geçmişi + Muayene Notları)
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccinationRecords)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Veterinarian)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.ClinicService)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet == null)
        {
            return NotFound();
        }

        // IDOR Koruması: Üye başka bir üyenin hayvan detayına erişemez!
        if (!IsAdmin && !IsVet && pet.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        return View(pet);
    }

    // CREATE (Form)
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Create()
    {
        var vm = new PetFormViewModel
        {
            OwnerId = CurrentUserId
        };

        if (IsAdmin)
        {
            vm.Owners = await GetOwnerSelectListAsync();
        }

        return View(vm);
    }

    // CREATE (Kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (IsAdmin)
        {
            model.Owners = await GetOwnerSelectListAsync();
        }

        ValidatePhotoFile(model.PhotoFile);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ownerId = IsAdmin && !string.IsNullOrWhiteSpace(model.OwnerId)
            ? model.OwnerId
            : CurrentUserId;

        string? photoUrl = null;
        if (model.PhotoFile is { Length: > 0 })
        {
            photoUrl = await SavePhotoAsync(model.PhotoFile);
        }

        var pet = new Pet
        {
            OwnerId = ownerId,
            Name = model.Name.Trim(),
            Species = model.Species.Trim(),
            Breed = model.Breed.Trim(),
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            PhotoUrl = photoUrl,
            Notes = model.Notes?.Trim()
        };

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{pet.Name}' başarıyla kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (Form)
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (pet == null)
        {
            return NotFound();
        }

        // IDOR Koruması
        if (!IsAdmin && pet.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        var vm = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            Notes = pet.Notes,
            ExistingPhotoUrl = pet.PhotoUrl,
            OwnerId = pet.OwnerId
        };

        if (IsAdmin)
        {
            vm.Owners = await GetOwnerSelectListAsync();
        }

        return View(vm);
    }

    // UPDATE (Kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == id);
        if (pet == null)
        {
            return NotFound();
        }

        // IDOR Koruması
        if (!IsAdmin && pet.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        if (IsAdmin)
        {
            model.Owners = await GetOwnerSelectListAsync();
        }

        model.ExistingPhotoUrl = pet.PhotoUrl;
        ValidatePhotoFile(model.PhotoFile);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.PhotoFile is { Length: > 0 })
        {
            pet.PhotoUrl = await SavePhotoAsync(model.PhotoFile);
        }

        pet.Name = model.Name.Trim();
        pet.Species = model.Species.Trim();
        pet.Breed = model.Breed.Trim();
        pet.BirthDate = model.BirthDate;
        pet.WeightKg = model.WeightKg;
        pet.Notes = model.Notes?.Trim();

        if (IsAdmin && !string.IsNullOrWhiteSpace(model.OwnerId))
        {
            pet.OwnerId = model.OwnerId;
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{pet.Name}' bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE (Onay Ekranı)
    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet == null)
        {
            return NotFound();
        }

        // IDOR Koruması
        if (!IsAdmin && pet.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        return View(pet);
    }

    // DELETE (Onaylandı)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == id);
        if (pet == null)
        {
            return NotFound();
        }

        // IDOR Koruması
        if (!IsAdmin && pet.OwnerId != CurrentUserId)
        {
            return Forbid();
        }

        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"'{pet.Name}' kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void ValidatePhotoFile(IFormFile? photoFile)
    {
        if (photoFile is not { Length: > 0 })
        {
            return;
        }

        if (photoFile.Length > MaxPhotoBytes)
        {
            ModelState.AddModelError(nameof(PetFormViewModel.PhotoFile), "Fotoğraf boyutu en fazla 5 MB olabilir.");
            return;
        }

        var ext = Path.GetExtension(photoFile.FileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(ext))
        {
            ModelState.AddModelError(nameof(PetFormViewModel.PhotoFile), "Yalnızca .jpg, .jpeg, .png, .webp veya .gif formatında görsel yükleyebilirsiniz.");
        }
    }

    private async Task<string> SavePhotoAsync(IFormFile photoFile)
    {
        var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsFolder);

        var ext = Path.GetExtension(photoFile.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadsFolder, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await photoFile.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }

    private async Task<List<SelectListItem>> GetOwnerSelectListAsync()
    {
        return await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.FullName} ({u.Email})"
            })
            .ToListAsync();
    }
}

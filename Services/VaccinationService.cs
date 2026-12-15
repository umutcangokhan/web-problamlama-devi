using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Models;

namespace VetKlinik.Services;

/// <summary>
/// Evcil hayvanların geçmiş ve yaklaşan aşı takvimini sorgulayan ortak servis.
/// Hem MVC, hem REST API hem de MCP "asi_takvimi" aracı tarafından kullanılır.
/// </summary>
public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _context;

    public VaccinationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PetVaccinationScheduleDto?> GetScheduleByPetIdAsync(
        int petId,
        string? currentUserId,
        bool canAccessAll)
    {
        var query = _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccinationRecords)
            .Where(p => p.Id == petId);

        // Yetkilendirme (IDOR Koruması): Admin veya Veteriner değilse sadece kendi hayvanını görebilir
        if (!canAccessAll)
        {
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return null;
            }
            query = query.Where(p => p.OwnerId == currentUserId);
        }

        var pet = await query.FirstOrDefaultAsync();
        return pet == null ? null : MapToScheduleDto(pet);
    }

    public async Task<PetVaccinationScheduleDto?> GetScheduleByPetNameAsync(
        string petName,
        string currentUserId,
        bool canAccessAll)
    {
        if (string.IsNullOrWhiteSpace(petName))
        {
            return null;
        }

        var normalizedName = petName.Trim().ToLower();

        var query = _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccinationRecords)
            .Where(p => p.Name.ToLower() == normalizedName || p.Name.ToLower().Contains(normalizedName));

        // MCP veya kullanıcı sorgusunda yalnızca ilgili kullanıcının kendi hayvanı döndürülür
        if (!canAccessAll)
        {
            query = query.Where(p => p.OwnerId == currentUserId);
        }

        var pet = await query
            .OrderByDescending(p => p.Name.ToLower() == normalizedName)
            .FirstOrDefaultAsync();

        return pet == null ? null : MapToScheduleDto(pet);
    }

    private static PetVaccinationScheduleDto MapToScheduleDto(Pet pet)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var pastList = pet.VaccinationRecords
            .OrderByDescending(v => v.AdministeredDate)
            .Select(v => MapItem(v, today))
            .ToList();

        // Bir sonraki doz tarihi bugün veya gelecekte olan yaklaşan aşılar
        var upcomingList = pet.VaccinationRecords
            .Where(v => v.NextDoseDate.HasValue && v.NextDoseDate.Value >= today)
            .OrderBy(v => v.NextDoseDate)
            .Select(v => MapItem(v, today))
            .ToList();

        return new PetVaccinationScheduleDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            OwnerName = pet.Owner?.FullName ?? string.Empty,
            PastVaccinations = pastList,
            UpcomingVaccinations = upcomingList
        };
    }

    private static VaccinationItemDto MapItem(VaccinationRecord record, DateOnly today)
    {
        int? daysUntil = record.NextDoseDate.HasValue
            ? record.NextDoseDate.Value.DayNumber - today.DayNumber
            : null;

        return new VaccinationItemDto
        {
            Id = record.Id,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDoseDate = record.NextDoseDate,
            DaysUntilNextDose = daysUntil,
            Notes = record.Notes
        };
    }
}

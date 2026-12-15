using VetKlinik.DTOs;

namespace VetKlinik.Services;

public interface IVaccinationService
{
    /// <summary>
    /// Evcil hayvan ID'sine göre geçmiş ve yaklaşan aşıları döner.
    /// Yetki kontrolü yapar: Üye yalnızca kendi hayvanının aşılarını görebilir.
    /// </summary>
    Task<PetVaccinationScheduleDto?> GetScheduleByPetIdAsync(
        int petId,
        string? currentUserId,
        bool canAccessAll);

    /// <summary>
    /// Evcil hayvan adına göre (Örn: "Pamuk") ilgili kullanıcının hayvanının aşı takvimini döner.
    /// Özellikle MCP "asi_takvimi(hayvanAdi)" aracı ve arama sorguları için kullanılır.
    /// </summary>
    Task<PetVaccinationScheduleDto?> GetScheduleByPetNameAsync(
        string petName,
        string currentUserId,
        bool canAccessAll);
}

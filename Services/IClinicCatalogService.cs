using VetKlinik.DTOs;

namespace VetKlinik.Services;

public interface IClinicCatalogService
{
    /// <summary>
    /// LINQ sorguları ile veteriner hekimleri uzmanlık alanı veya verdiği hizmete göre filtreleyerek listeler.
    /// </summary>
    Task<List<VeterinarianDto>> GetVeterinariansAsync(
        string? specialtyFilter = null,
        int? serviceIdFilter = null,
        bool onlyActive = true);

    /// <summary>
    /// Kliniğin sunduğu aktif hizmetleri DTO olarak listeler.
    /// </summary>
    Task<List<ServiceSummaryDto>> GetActiveServicesAsync();

    /// <summary>
    /// LINQ kullanarak hizmet türüne göre randevu sayısı ve toplam ciro raporunu üretir.
    /// </summary>
    Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync(
        DateTime? startDate = null,
        DateTime? endDate = null);
}

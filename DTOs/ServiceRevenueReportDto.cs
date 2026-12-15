namespace VetKlinik.DTOs;

/// <summary>
/// Hizmet türüne göre randevu sayısı ve ciro raporunu taşıyan DTO (LINQ Raporlama).
/// </summary>
public class ServiceRevenueReportDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public decimal CurrentUnitPrice { get; set; }
    public int TotalAppointmentCount { get; set; }
    public int ApprovedOrCompletedCount { get; set; }
    public int PendingCount { get; set; }
    public decimal TotalRevenue { get; set; }
}

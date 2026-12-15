namespace VetKlinik.DTOs;

/// <summary>
/// Veteriner hekim bilgilerini dış dünyaya (REST API / MCP) taşırken kullanılan DTO.
/// Veritabanı Entity'sini doğrudan açmak yerine yalnızca gerekli alanları döndürür.
/// </summary>
public class VeterinarianDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Specialties { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Biography { get; set; }
    public bool IsActive { get; set; }
    public List<ServiceSummaryDto> Services { get; set; } = new();
    public List<AvailabilitySummaryDto> Availabilities { get; set; } = new();
}

public class ServiceSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
}

public class AvailabilitySummaryDto
{
    public string DayName { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
}

namespace VetKlinik.DTOs;

/// <summary>
/// Bir evcil hayvanın geçmiş ve yaklaşan aşı takvimini taşıyan DTO.
/// Hem REST API hem de MCP "asi_takvimi" aracı tarafından kullanılır.
/// </summary>
public class PetVaccinationScheduleDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public List<VaccinationItemDto> PastVaccinations { get; set; } = new();
    public List<VaccinationItemDto> UpcomingVaccinations { get; set; } = new();
}

public class VaccinationItemDto
{
    public int Id { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly AdministeredDate { get; set; }
    public DateOnly? NextDoseDate { get; set; }
    public int? DaysUntilNextDose { get; set; }
    public string? Notes { get; set; }
}

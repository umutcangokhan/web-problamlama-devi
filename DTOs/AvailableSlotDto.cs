namespace VetKlinik.DTOs;

/// <summary>
/// Belirli bir tarih ve hizmet için uygun hekimleri ve boş randevu saatlerini taşıyan DTO.
/// Hem MVC randevu ekranı, hem REST API hem de MCP "uygun_saatler" aracı bu modeli kullanır.
/// </summary>
public class VeterinarianAvailableSlotsDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string Specialties { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public DateOnly Date { get; set; }
    public List<string> AvailableTimes { get; set; } = new();
}

using VetKlinik.DTOs;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

/// <summary>
/// Ana sayfada kliniğin sunduğu hizmetleri, hekim kadrosunu ve çalışma saatlerini tek modelde taşır.
/// </summary>
public class HomeIndexViewModel
{
    public List<ServiceSummaryDto> Services { get; set; } = new();
    public List<VeterinarianDto> Veterinarians { get; set; } = new();
    public List<ClinicWorkingHour> WorkingHours { get; set; } = new();
}

using System.ComponentModel.DataAnnotations;

namespace VetKlinik.DTOs;

/// <summary>
/// Yeni randevu oluşturma isteği için ortak girdi modeli (MVC, REST API ve MCP ortak kullanır).
/// </summary>
public class CreateAppointmentRequestDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    public int ClinicServiceId { get; set; }

    [Required(ErrorMessage = "Randevu başlangıç tarih ve saati zorunludur.")]
    public DateTime StartTime { get; set; }

    [StringLength(500, ErrorMessage = "Randevu notu en fazla 500 karakter olabilir.")]
    public string? CustomerNotes { get; set; }
}

/// <summary>
/// Randevu işlemlerinin sonucunu (başarılı mı, çakışma/hata nedeni nedir) döndüren sarmalayıcı model.
/// </summary>
public class AppointmentResultDto
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public AppointmentDto? Appointment { get; set; }

    public static AppointmentResultDto Ok(AppointmentDto dto) =>
        new() { Success = true, Appointment = dto };

    public static AppointmentResultDto Fail(string errorMessage) =>
        new() { Success = false, ErrorMessage = errorMessage };
}

public class AppointmentDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public int ClinicServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Fee { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? CustomerNotes { get; set; }
    public string? ExaminationNotes { get; set; }
}

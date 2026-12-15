using VetKlinik.DTOs;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IAppointmentService
{
    /// <summary>
    /// Belirli bir tarih ve hizmet için (hizmet süresini dikkate alarak) uygun hekimleri ve boş saatleri döner.
    /// </summary>
    Task<List<VeterinarianAvailableSlotsDto>> GetAvailableSlotsAsync(
        int clinicServiceId,
        DateOnly date,
        int? veterinarianId = null);

    /// <summary>
    /// Randevu saatinin klinik çalışma saatine, hekim müsaitliğine ve önceki randevulara (hizmet süresi dahil)
    /// uygun olup olmadığını doğrular. Hata varsa açıklayıcı mesaj döner; uygunsa null döner.
    /// </summary>
    Task<string?> ValidateSlotAsync(
        CreateAppointmentRequestDto request,
        string currentUserId,
        bool isAdmin = false,
        int? excludeAppointmentId = null);

    /// <summary>
    /// Tüm çakışma ve yetki kurallarını kontrol ederek "Bekliyor" durumunda yeni randevu oluşturur.
    /// </summary>
    Task<AppointmentResultDto> CreateAppointmentAsync(
        CreateAppointmentRequestDto request,
        string currentUserId,
        bool isAdmin = false);

    /// <summary>
    /// Randevu onaylama, reddetme, tamamlama (muayene notu girme) veya iptal etme işlemini yetki kontrolüyle yapar.
    /// </summary>
    Task<AppointmentResultDto> UpdateStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        string currentUserId,
        bool isAdmin,
        bool isVeterinarian,
        string? examinationNotes = null);

    /// <summary>
    /// Kullanıcının rolüne göre yalnızca görmeye yetkili olduğu randevuları DTO olarak listeler.
    /// </summary>
    Task<List<AppointmentDto>> GetAppointmentsForUserAsync(
        string currentUserId,
        bool isAdmin,
        bool isVeterinarian);
}

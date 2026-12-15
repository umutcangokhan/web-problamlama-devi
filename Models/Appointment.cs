using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models;

/// <summary>
/// Hayvan sahiplerinin evcil hayvanı, hizmeti ve hekimi seçerek oluşturduğu randevu tablosu.
/// Randevu anındaki hizmet süresi (DurationMinutes) ve ücreti (Fee) geçmiş kayıtların
/// bozulmaması için randevu satırında ayrıca saklanır.
/// </summary>
public class Appointment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ClinicServiceId { get; set; }
    public ClinicService? ClinicService { get; set; }

    [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
    [Display(Name = "Başlangıç Zamanı")]
    public DateTime StartTime { get; set; }

    [Display(Name = "Bitiş Zamanı")]
    public DateTime EndTime { get; set; }

    // Randevu oluşturulduğu andaki hizmet süresi (dakika)
    [Range(5, 480)]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; }

    // Randevu oluşturulduğu andaki hizmet ücreti (TL)
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (₺)")]
    public decimal Fee { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

    [StringLength(500, ErrorMessage = "Şikayet/Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Şikayet / Randevu Notu")]
    public string? CustomerNotes { get; set; }

    // Tamamlanan randevular için ilgili veteriner hekimin girdiği muayene notu
    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    [Display(Name = "Hekim Muayene Notu")]
    public string? ExaminationNotes { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

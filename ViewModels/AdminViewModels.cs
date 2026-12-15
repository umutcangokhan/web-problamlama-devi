using System.ComponentModel.DataAnnotations;
using VetKlinik.DTOs;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalPetCount { get; set; }
    public int ActiveVetCount { get; set; }
    public int ActiveServiceCount { get; set; }
    public int PendingAppointmentCount { get; set; }
    public int TotalAppointmentCount { get; set; }
    public decimal TotalRevenue { get; set; }

    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public List<ServiceRevenueReportDto> RevenueByService { get; set; } = new();
    public List<AppointmentDto> RecentPendingAppointments { get; set; } = new();
}

public class ClinicWorkingHoursFormViewModel
{
    public List<ClinicWorkingHour> Days { get; set; } = new();
}

public class VeterinarianFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Hekim Adı Soyadı")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanları zorunludur.")]
    [StringLength(200, ErrorMessage = "Uzmanlık alanı en fazla 200 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [StringLength(500, ErrorMessage = "Özgeçmiş en fazla 500 karakter olabilir.")]
    [Display(Name = "Hakkında / Özgeçmiş")]
    public string? Biography { get; set; }

    [Display(Name = "Aktif Görevde mi?")]
    public bool IsActive { get; set; } = true;

    // Veterinerin sisteme giriş yapabilmesi için kullanıcı hesabı bilgileri
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-Posta Adresi (Veteriner Rolü)")]
    public string? LoginEmail { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş Şifresi")]
    public string? LoginPassword { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = new();

    [Display(Name = "Varsayılan Hafta İçi (09:00 - 17:00) Müsaitlik Saatlerini Otomatik Ekle")]
    public bool SeedDefaultAvailability { get; set; } = true;

    public List<ClinicService> AvailableServices { get; set; } = new();
}

public class VeterinarianAvailabilityPageViewModel
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public List<VeterinarianAvailability> ExistingAvailabilities { get; set; } = new();

    // Yeni müsaitlik ekleme formu alanları
    [Required]
    [Display(Name = "Gün")]
    public DayOfWeek NewDayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly NewStartTime { get; set; } = new(9, 0);

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly NewEndTime { get; set; } = new(17, 0);
}

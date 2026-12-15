using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.DTOs;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

/// <summary>
/// Evcil hayvan ekleme ve düzenleme formu modeli (İsteğe bağlı fotoğraf yükleme destekli).
/// </summary>
public class PetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(60, ErrorMessage = "İsim en fazla 60 karakter olabilir.")]
    [Display(Name = "Evcil Hayvan Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Türü (Kedi, Köpek, Kuş vb.)")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(60, ErrorMessage = "Irk en fazla 60 karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.05, 500, ErrorMessage = "Kilo 0.05 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilosu (kg)")]
    public decimal WeightKg { get; set; } = 3.5m;

    [StringLength(300, ErrorMessage = "Notlar en fazla 300 karakter olabilir.")]
    [Display(Name = "Özel Notlar / Alerjiler")]
    public string? Notes { get; set; }

    [Display(Name = "Fotoğraf Yükle (İsteğe Bağlı)")]
    public IFormFile? PhotoFile { get; set; }

    public string? ExistingPhotoUrl { get; set; }

    // Admin hayvan eklerken/düzenlerken sahip seçebilsin diye (Üye için otomatik kendi ID'si atanır)
    [Display(Name = "Hayvan Sahibi")]
    public string? OwnerId { get; set; }
    public List<SelectListItem> Owners { get; set; } = new();
}

/// <summary>
/// Aşı kaydı ekleme ve düzenleme formu modeli.
/// </summary>
public class VaccinationFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    [Display(Name = "Bir Sonraki Doz Tarihi (İsteğe Bağlı)")]
    public DateOnly? NextDoseDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(1));

    [StringLength(300, ErrorMessage = "Not en fazla 300 karakter olabilir.")]
    [Display(Name = "Açıklama / Not")]
    public string? Notes { get; set; }

    public List<SelectListItem> Pets { get; set; } = new();
}

/// <summary>
/// Randevu oluşturma ve düzenleme formu modeli.
/// </summary>
public class AppointmentFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Alınacak Hizmet")]
    public int ClinicServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Randevu saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly AppointmentTime { get; set; } = new(10, 0);

    [StringLength(500, ErrorMessage = "Şikayet/Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Şikayet / Randevu Notu")]
    public string? CustomerNotes { get; set; }

    public List<SelectListItem> Pets { get; set; } = new();
    public List<SelectListItem> Services { get; set; } = new();
    public List<SelectListItem> Veterinarians { get; set; } = new();
}

/// <summary>
/// Veteriner hekimin tamamlanan randevuya muayene notu girmesi için kullanılan model.
/// </summary>
public class CompleteAppointmentViewModel
{
    [Required]
    public int AppointmentId { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    [Display(Name = "Hekim Muayene Notu")]
    public string ExaminationNotes { get; set; } = string.Empty;
}

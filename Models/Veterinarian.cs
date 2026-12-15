using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>
/// Klinikte görev yapan veteriner hekimlerin profil bilgilerini ve uzmanlık alanlarını tutar.
/// ApplicationUserId üzerinden Veteriner rolündeki kullanıcı hesabıyla eşleşir.
/// </summary>
public class Veterinarian
{
    public int Id { get; set; }

    // Veterinerin sisteme giriş yaptığı kullanıcı hesabı (Opsiyonel/Bağlı)
    [Display(Name = "Kullanıcı Hesabı")]
    public string? ApplicationUserId { get; set; }
    public ApplicationUser? User { get; set; }

    [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Hekim Adı Soyadı")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanları zorunludur.")]
    [StringLength(200, ErrorMessage = "Uzmanlık alanı en fazla 200 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanları")]
    public string Specialties { get; set; } = string.Empty; // Örn: "Küçük Hayvan, Cerrahi, Dermatoloji"

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [StringLength(500, ErrorMessage = "Özgeçmiş en fazla 500 karakter olabilir.")]
    [Display(Name = "Hakkında / Özgeçmiş")]
    public string? Biography { get; set; }

    [Display(Name = "Aktif Görevde mi?")]
    public bool IsActive { get; set; } = true;

    // Navigation Properties
    // Hekimin verebildiği hizmetler (Çoka-Çok ilişki)
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

    // Hekimin haftalık müsaitlik saatleri (Bire-Çok ilişki)
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();

    // Hekime alınan randevular (Bire-Çok ilişki)
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

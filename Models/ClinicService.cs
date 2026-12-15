using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models;

/// <summary>
/// Kliniğin sunduğu hizmetleri (Muayene, Aşı, Kısırlaştırma, Diş Temizliği, Tıraş vb.) tutan tablo.
/// Hizmet süresi (DurationMinutes) randevu çakışma hesabında doğrudan kullanılır.
/// </summary>
public class ClinicService
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Hizmet süresi zorunludur.")]
    [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; } = 30;

    [Required(ErrorMessage = "Hizmet ücreti zorunludur.")]
    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 TL arasında olmalıdır.")]
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool IsActive { get; set; } = true;

    // Navigation Properties
    // Bu hizmeti verebilen veteriner hekimler (Çoka-Çok ilişki)
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

    // Bu hizmet için alınan randevular (Bire-Çok ilişki)
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

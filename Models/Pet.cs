using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models;

/// <summary>
/// Hayvan sahiplerinin sisteme kaydettiği evcil hayvanları tutan tablo.
/// Her hayvan bir üyeye (OwnerId) aittir; üye yalnızca kendi hayvanlarını görebilir ve yönetebilir.
/// </summary>
public class Pet
{
    public int Id { get; set; }

    // Hayvan sahibinin kullanıcı Id'si (Foreign Key -> ApplicationUser)
    [Display(Name = "Hayvan Sahibi")]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(60, ErrorMessage = "İsim en fazla 60 karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty; // Örn: "Pamuk"

    [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Türü")]
    public string Species { get; set; } = string.Empty; // Örn: "Kedi", "Köpek", "Kuş"

    [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
    [StringLength(60, ErrorMessage = "Irk en fazla 60 karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string Breed { get; set; } = string.Empty; // Örn: "Tekir", "Golden Retriever"

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; }

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.05, 500, ErrorMessage = "Kilo 0.05 ile 500 kg arasında olmalıdır.")]
    [Column(TypeName = "decimal(6,2)")]
    [Display(Name = "Kilosu (kg)")]
    public decimal WeightKg { get; set; }

    // İsteğe bağlı yüklenen fotoğrafın wwwroot içindeki yolu (Örn: "/uploads/pets/pamuk.jpg")
    [StringLength(255)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoUrl { get; set; }

    [StringLength(300, ErrorMessage = "Notlar en fazla 300 karakter olabilir.")]
    [Display(Name = "Özel Notlar / Alerjiler")]
    public string? Notes { get; set; }

    // Navigation Properties
    // Hayvanın aşı geçmişi ve gelecek aşı takvimi (1 - N ilişki)
    public ICollection<VaccinationRecord> VaccinationRecords { get; set; } = new List<VaccinationRecord>();

    // Hayvanın randevu ve muayene geçmişi (1 - N ilişki)
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

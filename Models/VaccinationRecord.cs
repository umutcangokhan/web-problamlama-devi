using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>
/// Evcil hayvanların yapılan ve yaklaşan aşı kayıtlarını tutan tablo.
/// MCP üzerindeki "asi_takvimi" aracı da bu tablodan beslenir.
/// </summary>
public class VaccinationRecord
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty; // Örn: "Karma Aşı", "Kuduz Aşısı"

    [Required(ErrorMessage = "Aşının yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Bir Sonraki Doz Tarihi")]
    public DateOnly? NextDoseDate { get; set; }

    [StringLength(300, ErrorMessage = "Not en fazla 300 karakter olabilir.")]
    [Display(Name = "Açıklama / Not")]
    public string? Notes { get; set; }
}

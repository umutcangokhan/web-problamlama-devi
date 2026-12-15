using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>
/// Veteriner hekimin haftanın hangi günlerinde ve hangi saat aralıklarında müsait olduğunu tutar.
/// Hayvan sahipleri yalnızca hekimin müsait olduğu saat aralıklarına randevu alabilir.
/// </summary>
public class VeterinarianAvailability
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; } = new(17, 0);

    [Display(Name = "Müsait mi?")]
    public bool IsAvailable { get; set; } = true;
}

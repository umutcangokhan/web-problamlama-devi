using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>
/// Kliniğin haftanın günlerine göre çalışma saatlerini tutan tablo.
/// Randevu alınırken önce kliniğin o gün ve saatte açık olup olmadığı buradan kontrol edilir.
/// </summary>
public class ClinicWorkingHour
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Açılış Saati")]
    public TimeOnly OpenTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly CloseTime { get; set; } = new(18, 0);

    [Display(Name = "Kapalı mı?")]
    public bool IsClosed { get; set; }
}

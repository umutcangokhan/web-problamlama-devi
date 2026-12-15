using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

/// <summary>
/// Randevunun onay ve yaşam döngüsü durumlarını belirten enum.
/// Randevu ilk oluşturulduğunda "Bekliyor" durumunda başlar.
/// </summary>
public enum AppointmentStatus
{
    [Display(Name = "Bekliyor")]
    Bekliyor = 0,

    [Display(Name = "Onaylandı")]
    Onaylandi = 1,

    [Display(Name = "Reddedildi")]
    Reddedildi = 2,

    [Display(Name = "Tamamlandı")]
    Tamamlandi = 3,

    [Display(Name = "İptal Edildi")]
    IptalEdildi = 4
}

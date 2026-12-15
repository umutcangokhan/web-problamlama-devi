namespace VetKlinik.Models;

/// <summary>
/// Veteriner Hekim ile Hizmet arasındaki Çoka-Çok (Many-to-Many) ara tablo.
/// Bir hekim birden fazla hizmet verebilir; bir hizmeti birden fazla hekim sunabilir.
/// </summary>
public class VeterinarianService
{
    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;

    public int ClinicServiceId { get; set; }
    public ClinicService ClinicService { get; set; } = null!;
}

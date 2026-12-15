using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

/// <summary>
/// ASP.NET Core IdentityUser sınıfını genişleten kullanıcı modelimiz.
/// Admin, Veteriner ve Üye (Hayvan Sahibi) rollerindeki tüm kullanıcılar bu tabloda tutulur.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Kayıt Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Yapay zekâ asistanının (MCP istemcisinin) bu kullanıcı adına güvenli şekilde
    /// bağlanabilmesi için kullanıcıya özel üretilen erişim anahtarı.
    /// </summary>
    [StringLength(100)]
    [Display(Name = "MCP Erişim Anahtarı")]
    public string? McpApiKey { get; set; }

    // Navigation Properties (İlişkiler)
    // Bir hayvan sahibinin birden fazla evcil hayvanı olabilir (1 - N ilişki)
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();

    // Eğer bu kullanıcı bir Veteriner Hekim ise hekim profiliyle bağlantısı (1 - 0..1 ilişki)
    public Veterinarian? VeterinarianProfile { get; set; }
}

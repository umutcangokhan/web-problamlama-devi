using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.DTOs;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

/// <summary>
/// Yapay zekâ asistanlarının (Claude Desktop, VS Code, MCP Inspector vb.) doğrudan çağırabileceği MCP araçları.
/// Şartname gereği:
/// 1) Tüm iş kuralları için MVC ve REST API ile aynı ortak servis katmanını kullanır.
/// 2) Yetkilendirme ile korunur ve yalnızca kimliği doğrulanan kullanıcının kendi verilerini döndürür.
/// </summary>
[McpServerToolType]
public class VetKlinikMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAppointmentService _appointmentService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IClinicCatalogService _catalogService;
    private readonly ApplicationDbContext _context;

    public VetKlinikMcpTools(
        IHttpContextAccessor httpContextAccessor,
        IAppointmentService appointmentService,
        IVaccinationService vaccinationService,
        IClinicCatalogService catalogService,
        ApplicationDbContext context)
    {
        _httpContextAccessor = httpContextAccessor;
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
        _catalogService = catalogService;
        _context = context;
    }

    private string? CurrentUserId =>
        _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ID'si ve tarih (YYYY-MM-DD) için o gün boş olan veteriner hekimleri ve uygun randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Alınacak hizmetin ID numarası (Örn: 1 = Genel Muayene, 2 = Aşı Uygulaması)")] int hizmetId,
        [Description("Sorgulanacak tarih (YYYY-MM-DD formatında, Örn: 2026-12-16)")] string tarih)
    {
        if (string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return Serialize(new { basarili = false, mesaj = "Yetkisiz erişim. Geçerli bir MCP anahtarı gereklidir." });
        }

        if (!DateOnly.TryParse(tarih, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return Serialize(new
            {
                basarili = false,
                mesaj = "Geçersiz tarih formatı. Lütfen tarihi YYYY-MM-DD (Örn: 2026-12-16) formatında gönderin."
            });
        }

        var slots = await _appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate);

        if (slots.Count == 0)
        {
            return Serialize(new
            {
                basarili = true,
                tarih = parsedDate.ToString("yyyy-MM-dd"),
                hizmetId,
                mesaj = "Seçilen tarihte bu hizmet için uygun hekim veya boş saat bulunamadı (Klinik kapalı veya tüm saatler dolu olabilir).",
                uygunHekimler = slots
            });
        }

        return Serialize(new
        {
            basarili = true,
            tarih = parsedDate.ToString("yyyy-MM-dd"),
            hizmetId,
            uygunHekimler = slots
        });
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapan hayvan sahibinin belirtilen isimdeki evcil hayvanının (Örn: 'Pamuk') geçmiş aşılarını ve yaklaşan aşı takvimini döner.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (Örn: Pamuk)")] string hayvanAdi)
    {
        var userId = CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." });
        }

        // Yalnızca ilgili kullanıcının kendi evcil hayvanı sorgulanır (canAccessAll: false)
        var schedule = await _vaccinationService.GetScheduleByPetNameAsync(hayvanAdi, userId, canAccessAll: false);

        if (schedule == null)
        {
            return Serialize(new
            {
                basarili = false,
                mesaj = $"Hesabınıza kayıtlı '{hayvanAdi}' isimli bir evcil hayvan bulunamadı."
            });
        }

        return Serialize(new
        {
            basarili = true,
            asiTakvimi = schedule
        });
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Seçilen evcil hayvan, hizmet, veteriner hekim ve tarih/saat için 'Bekliyor' durumunda yeni randevu oluşturur; saat uygun değilse veya çakışma varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Kullanıcıya ait evcil hayvanın ID numarası")] int evcilHayvanId,
        [Description("Alınacak hizmetin ID numarası")] int hizmetId,
        [Description("Seçilen veteriner hekimin ID numarası")] int veterinerId,
        [Description("Randevu başlangıç tarih ve saati (YYYY-MM-DD HH:mm formatında, Örn: 2026-12-16 14:00)")] string baslangicTarihSaat,
        [Description("İsteğe bağlı şikayet veya randevu notu")] string? sikayetNotu = null)
    {
        var userId = CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." });
        }

        if (!DateTime.TryParse(baslangicTarihSaat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var startDt))
        {
            return Serialize(new
            {
                basarili = false,
                mesaj = "Geçersiz tarih/saat formatı. Lütfen 'YYYY-MM-DD HH:mm' (Örn: 2026-12-16 14:00) formatında gönderin."
            });
        }

        var request = new CreateAppointmentRequestDto
        {
            PetId = evcilHayvanId,
            ClinicServiceId = hizmetId,
            VeterinarianId = veterinerId,
            StartTime = startDt,
            CustomerNotes = sikayetNotu
        };

        // Ortak servis katmanı üzerinden sahiplik, klinik saati, hekim müsaitliği ve çakışma kontrolleri yapılır
        var result = await _appointmentService.CreateAppointmentAsync(request, userId, isAdmin: false);

        if (!result.Success)
        {
            return Serialize(new
            {
                basarili = false,
                cakismaVeyaHataNedeni = result.ErrorMessage
            });
        }

        return Serialize(new
        {
            basarili = true,
            mesaj = "Randevunuz 'Bekliyor' durumunda başarıyla oluşturuldu.",
            randevu = result.Appointment
        });
    }

    [McpServerTool(Name = "hizmet_ve_hayvanlarim")]
    [Description("Kliniğin sunduğu aktif hizmetleri (ID, süre, ücret) ve yalnızca giriş yapan kullanıcıya ait kayıtlı evcil hayvanları (ID, ad, tür, ırk) listeler.")]
    public async Task<string> HizmetVeHayvanlarim()
    {
        var userId = CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." });
        }

        var services = await _catalogService.GetActiveServicesAsync();
        var myPets = await _context.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == userId)
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Species,
                p.Breed,
                p.BirthDate,
                p.WeightKg
            })
            .ToListAsync();

        var myAppointments = await _appointmentService.GetAppointmentsForUserAsync(userId, isAdmin: false, isVeterinarian: false);

        return Serialize(new
        {
            basarili = true,
            evcilHayvanlarim = myPets,
            klinikHizmetleri = services,
            mevcutRandevularim = myAppointments
        });
    }

    private static string Serialize(object payload) => JsonSerializer.Serialize(payload, JsonOptions);
}

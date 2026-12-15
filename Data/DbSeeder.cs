using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

/// <summary>
/// Uygulama ilk kez ayağa kalktığında veritabanı tablolarını günceller (Migrate),
/// zorunlu rolleri, Admin hesabını (b241210098@sakarya.edu.tr / sau) ve örnek verileri oluşturur.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Bekleyen Migration varsa otomatik uygula (Veritabanı yoksa oluşturur)
        await context.Database.MigrateAsync();

        // 1) Rolleri Oluştur (Admin, Veteriner, Uye)
        string[] roles = [AppRoles.Admin, AppRoles.Veteriner, AppRoles.Uye];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2) Ödev Şartnamesindeki Zorunlu Admin Hesabı: b241210098@sakarya.edu.tr / Şifre: sau
        const string adminEmail = "b241210098@sakarya.edu.tr";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "Umut Can Gökhan",
                McpApiKey = "mcp-admin-" + Guid.NewGuid().ToString("N")[..16]
            };

            var result = await userManager.CreateAsync(adminUser, "sau");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
            }
        }

        // 3) Klinik Çalışma Saatleri (Haftanın 7 Günü)
        if (!await context.ClinicWorkingHours.AnyAsync())
        {
            var workingHours = new List<ClinicWorkingHour>
            {
                new() { DayOfWeek = DayOfWeek.Monday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(18, 0), IsClosed = false },
                new() { DayOfWeek = DayOfWeek.Tuesday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(18, 0), IsClosed = false },
                new() { DayOfWeek = DayOfWeek.Wednesday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(18, 0), IsClosed = false },
                new() { DayOfWeek = DayOfWeek.Thursday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(18, 0), IsClosed = false },
                new() { DayOfWeek = DayOfWeek.Friday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(18, 0), IsClosed = false },
                new() { DayOfWeek = DayOfWeek.Saturday, OpenTime = new TimeOnly(10, 0), CloseTime = new TimeOnly(16, 0), IsClosed = false },
                new() { DayOfWeek = DayOfWeek.Sunday, OpenTime = new TimeOnly(9, 0), CloseTime = new TimeOnly(18, 0), IsClosed = true }
            };
            context.ClinicWorkingHours.AddRange(workingHours);
            await context.SaveChangesAsync();
        }

        // 4) Kliniğin Sunduğu Hizmetler
        if (!await context.ClinicServices.AnyAsync())
        {
            var services = new List<ClinicService>
            {
                new() { Name = "Genel Muayene", Description = "Kapsamlı fiziksel kontrol ve genel sağlık değerlendirmesi.", DurationMinutes = 30, Price = 600m, IsActive = true },
                new() { Name = "Aşı Uygulaması", Description = "Karma, kuduz, lösemi ve parazit aşı uygulamaları.", DurationMinutes = 20, Price = 450m, IsActive = true },
                new() { Name = "Kısırlaştırma Operasyonu", Description = "Anestezi altında steril cerrahi kısırlaştırma işlemi.", DurationMinutes = 90, Price = 3500m, IsActive = true },
                new() { Name = "Diş Temizliği ve Ağız Bakımı", Description = "Ultrasonik diş taşı temizliği ve ağız sağlığı bakımı.", DurationMinutes = 45, Price = 1200m, IsActive = true },
                new() { Name = "Tıraş ve Bakım", Description = "Hijyenik tüy kesimi, tırnak kesimi ve medikal banyo bakımı.", DurationMinutes = 60, Price = 800m, IsActive = true }
            };
            context.ClinicServices.AddRange(services);
            await context.SaveChangesAsync();
        }

        // 5) Örnek Veteriner Hekimler (Giriş hesapları, uzmanlıklar, verdikleri hizmetler ve müsaitlik saatleri)
        if (!await context.Veterinarians.AnyAsync())
        {
            var allServices = await context.ClinicServices.ToListAsync();

            // Veteriner 1: Dr. Ayşe Yılmaz
            var vet1User = await EnsureUserAsync(userManager, "ayse.yilmaz@vetklinik.com", "vet123", "Uzm. Vet. Hekim Ayşe Yılmaz", AppRoles.Veteriner);
            var vet1 = new Veterinarian
            {
                ApplicationUserId = vet1User.Id,
                FullName = "Uzm. Vet. Hekim Ayşe Yılmaz",
                Specialties = "Küçük Hayvan, Dahiliye, Dermatoloji",
                Phone = "0532 111 22 33",
                Biography = "10 yıllık klinik deneyimiyle kedi ve köpek iç hastalıkları ile koruyucu hekimlik alanında uzman.",
                IsActive = true
            };

            // Veteriner 2: Dr. Mehmet Kaya
            var vet2User = await EnsureUserAsync(userManager, "mehmet.kaya@vetklinik.com", "vet123", "Op. Vet. Hekim Mehmet Kaya", AppRoles.Veteriner);
            var vet2 = new Veterinarian
            {
                ApplicationUserId = vet2User.Id,
                FullName = "Op. Vet. Hekim Mehmet Kaya",
                Specialties = "Cerrahi, Diş Hekimliği, Egzotik Hayvan",
                Phone = "0533 444 55 66",
                Biography = "Yumuşak doku cerrahisi, ağız-diş sağlığı ve egzotik pet bakımı alanlarında uzman veteriner hekim.",
                IsActive = true
            };

            context.Veterinarians.AddRange(vet1, vet2);
            await context.SaveChangesAsync();

            // Hekimlerin verebildiği hizmetler (Çoka-Çok)
            var muayene = allServices.First(s => s.Name == "Genel Muayene");
            var asi = allServices.First(s => s.Name == "Aşı Uygulaması");
            var kisirlastirma = allServices.First(s => s.Name == "Kısırlaştırma Operasyonu");
            var dis = allServices.First(s => s.Name == "Diş Temizliği ve Ağız Bakımı");
            var tiras = allServices.First(s => s.Name == "Tıraş ve Bakım");

            context.VeterinarianServices.AddRange(
                new VeterinarianService { VeterinarianId = vet1.Id, ClinicServiceId = muayene.Id },
                new VeterinarianService { VeterinarianId = vet1.Id, ClinicServiceId = asi.Id },
                new VeterinarianService { VeterinarianId = vet1.Id, ClinicServiceId = tiras.Id },
                new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = muayene.Id },
                new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = kisirlastirma.Id },
                new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = dis.Id }
            );

            // Hekimlerin haftalık müsaitlik saatleri
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                {
                    VeterinarianId = vet1.Id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0),
                    IsAvailable = true
                });

                context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                {
                    VeterinarianId = vet2.Id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(10, 0),
                    EndTime = new TimeOnly(18, 0),
                    IsAvailable = true
                });
            }

            // Cumartesi Dr. Ayşe müsait
            context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet1.Id,
                DayOfWeek = DayOfWeek.Saturday,
                StartTime = new TimeOnly(10, 0),
                EndTime = new TimeOnly(15, 0),
                IsAvailable = true
            });

            await context.SaveChangesAsync();
        }

        // 6) Örnek Hayvan Sahibi (Üye), Evcil Hayvan ("Pamuk" ve "Karabaş"), Aşı Kaydı ve Randevu
        if (!await context.Pets.AnyAsync())
        {
            var memberUser = await EnsureUserAsync(userManager, "ali.demir@ornek.com", "uye123", "Ali Demir", AppRoles.Uye);

            var pamuk = new Pet
            {
                OwnerId = memberUser.Id,
                Name = "Pamuk",
                Species = "Kedi",
                Breed = "Tekir",
                BirthDate = new DateOnly(2024, 5, 12),
                WeightKg = 4.20m,
                Notes = "Tavuklu mamaya hafif hassasiyeti var."
            };

            var karabas = new Pet
            {
                OwnerId = memberUser.Id,
                Name = "Karabaş",
                Species = "Köpek",
                Breed = "Golden Retriever",
                BirthDate = new DateOnly(2023, 8, 20),
                WeightKg = 28.50m,
                Notes = "Çok uysal, aşı kartı tam."
            };

            context.Pets.AddRange(pamuk, karabas);
            await context.SaveChangesAsync();

            var today = DateOnly.FromDateTime(DateTime.Today);

            // Pamuk ve Karabaş için geçmiş ve yaklaşan aşı kayıtları
            context.VaccinationRecords.AddRange(
                new VaccinationRecord
                {
                    PetId = pamuk.Id,
                    VaccineName = "Karma Aşı (FVRCP)",
                    AdministeredDate = today.AddMonths(-11),
                    NextDoseDate = today.AddMonths(1),
                    Notes = "Yıllık tekrar dozu yaklaşıyor."
                },
                new VaccinationRecord
                {
                    PetId = pamuk.Id,
                    VaccineName = "Kuduz Aşısı",
                    AdministeredDate = today.AddMonths(-6),
                    NextDoseDate = today.AddMonths(6),
                    Notes = "Sorunsuz uygulandı."
                },
                new VaccinationRecord
                {
                    PetId = karabas.Id,
                    VaccineName = "İç-Dış Parazit Uygulaması",
                    AdministeredDate = today.AddMonths(-2),
                    NextDoseDate = today.AddDays(10),
                    Notes = "3 aylık periyodik koruma."
                }
            );

            // Örnek Randevular (1 Tamamlanmış + Muayene Notlu, 1 Bekliyor)
            var vet1 = await context.Veterinarians.FirstAsync();
            var muayene = await context.ClinicServices.FirstAsync(s => s.Name == "Genel Muayene");

            var pastDate = NextWeekday(DateTime.Today.AddDays(-3)).AddHours(11);
            var futureDate = NextWeekday(DateTime.Today.AddDays(2)).AddHours(14);

            context.Appointments.AddRange(
                new Appointment
                {
                    PetId = pamuk.Id,
                    VeterinarianId = vet1.Id,
                    ClinicServiceId = muayene.Id,
                    StartTime = pastDate,
                    EndTime = pastDate.AddMinutes(muayene.DurationMinutes),
                    DurationMinutes = muayene.DurationMinutes,
                    Fee = muayene.Price,
                    Status = AppointmentStatus.Tamamlandi,
                    CustomerNotes = "Rutin genel sağlık kontrolü.",
                    ExaminationNotes = "Ateş ve kalp ritmi normal. Tüy yapısı sağlıklı, kilo kontrolü iyi durumda."
                },
                new Appointment
                {
                    PetId = karabas.Id,
                    VeterinarianId = vet1.Id,
                    ClinicServiceId = muayene.Id,
                    StartTime = futureDate,
                    EndTime = futureDate.AddMinutes(muayene.DurationMinutes),
                    DurationMinutes = muayene.DurationMinutes,
                    Fee = muayene.Price,
                    Status = AppointmentStatus.Bekliyor,
                    CustomerNotes = "Sol kulakta kaşıntı şikayeti var."
                }
            );

            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                McpApiKey = "mcp-" + Guid.NewGuid().ToString("N")[..20]
            };
            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }
        return user;
    }

    private static DateTime NextWeekday(DateTime date)
    {
        while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            date = date.AddDays(1);
        }
        return date;
    }
}

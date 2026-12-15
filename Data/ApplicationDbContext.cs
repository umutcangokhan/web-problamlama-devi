using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

/// <summary>
/// Veritabanı ile C# sınıflarımız (Entity'ler) arasındaki köprüyü kuran sınıf.
/// IdentityDbContext'ten miras aldığı için kullanıcı ve rol tabloları da otomatik dahil olur.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Veritabanındaki tablolarımız (DbSet'ler)
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tablolarının anahtarlarının kurulması için base çağrısı zorunludur
        base.OnModelCreating(builder);

        // 1) Veteriner - Hizmet Çoka-Çok (Many-to-Many) ara tablosu için Birleşik Anahtar (Composite Key)
        builder.Entity<VeterinarianService>()
            .HasKey(vs => new { vs.VeterinarianId, vs.ClinicServiceId });

        builder.Entity<VeterinarianService>()
            .HasOne(vs => vs.Veterinarian)
            .WithMany(v => v.VeterinarianServices)
            .HasForeignKey(vs => vs.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinarianService>()
            .HasOne(vs => vs.ClinicService)
            .WithMany(s => s.VeterinarianServices)
            .HasForeignKey(vs => vs.ClinicServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // 2) Veteriner Hekim ile Kullanıcı Hesabı (1 - 0..1) ilişkisi
        builder.Entity<Veterinarian>()
            .HasOne(v => v.User)
            .WithOne(u => u.VeterinarianProfile)
            .HasForeignKey<Veterinarian>(v => v.ApplicationUserId)
            .OnDelete(DeleteBehavior.SetNull);

        // 3) Klinik çalışma saatlerinde her gün (Pazartesi..Pazar) tekil olmalı
        builder.Entity<ClinicWorkingHour>()
            .HasIndex(c => c.DayOfWeek)
            .IsUnique();

        // 4) MCP erişim anahtarı tekil (Unique) olmalı
        builder.Entity<ApplicationUser>()
            .HasIndex(u => u.McpApiKey)
            .IsUnique();

        // 5) Evcil Hayvan -> Sahibi (1 - N) ve Aşı Kayıtları (1 - N)
        builder.Entity<Pet>()
            .HasOne(p => p.Owner)
            .WithMany(u => u.Pets)
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VaccinationRecord>()
            .HasOne(vr => vr.Pet)
            .WithMany(p => p.VaccinationRecords)
            .HasForeignKey(vr => vr.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        // 6) Randevu ilişkileri (Geçmiş kayıt bütünlüğü için Restrict)
        builder.Entity<Appointment>()
            .HasOne(a => a.Pet)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Appointment>()
            .HasOne(a => a.Veterinarian)
            .WithMany(v => v.Appointments)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.ClinicService)
            .WithMany(s => s.Appointments)
            .HasForeignKey(a => a.ClinicServiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası, Adı Soyadı:** B241210098 - Umut Can Gökhan
- **Ders Grubu:** 1A
- **GitHub Bağlantısı:** https://github.com/umutcangokhan/web-problamlama-devi

---

## Proje Tanıtımı

Bu proje, Sakarya Üniversitesi Web Programlama dersi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** mimarisi kullanılarak geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem üzerinden:
- Kliniğin çalışma saatleri, sunduğu hizmetler (süre ve ücret bilgileriyle) ve görev yapan veteriner hekimler (uzmanlık alanları, verebildikleri hizmetler ve müsaitlik saatleriyle) yönetilebilmektedir.
- Hayvan sahipleri sisteme üye olarak evcil hayvanlarını kaydedebilmekte, aşı geçmişi ve yaklaşan aşı takvimini takip edebilmekte, hizmet süresi ve hekim müsaitliğine göre çakışma kontrolü yapılarak randevu alabilmektedir.
- Veteriner hekimler kendilerine alınan randevuları onaylayıp reddedebilmekte ve tamamlanan muayeneler için muayene notu girebilmektedir.
- Ortak servis katmanı üzerinden hem **MVC arayüzü**, hem **LINQ destekli REST API (DTO tabanlı)** hem de yapay zekâ asistanlarının doğrudan çağırabileceği yetkilendirmeli **MCP (Model Context Protocol)** sunucusu hizmet vermektedir.

---

## Kullanılan Teknolojiler

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** SQLite, Entity Framework Core (Code First, Migration), LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- **Frontend:** HTML5, CSS3, Bootstrap 5, JavaScript, jQuery Validation

---

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahiptir (1-N)"
    ApplicationUser ||--o| Veterinarian : "hekim hesabi (1-0..1)"
    Pet ||--o{ VaccinationRecord : "asi kayitlari (1-N)"
    Pet ||--o{ Appointment : "randevulari (1-N)"
    Veterinarian ||--o{ VeterinarianAvailability : "musaitlik saatleri (1-N)"
    Veterinarian ||--o{ VeterinarianService : "verebildigi hizmetler"
    ClinicService ||--o{ VeterinarianService : "sunan hekimler"
    Veterinarian ||--o{ Appointment : "atanan randevular (1-N)"
    ClinicService ||--o{ Appointment : "secilen hizmet (1-N)"

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string McpApiKey
        datetime CreatedAt
    }

    ClinicWorkingHour {
        int Id PK
        int DayOfWeek
        time OpenTime
        time CloseTime
        bool IsClosed
    }

    ClinicService {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }

    Veterinarian {
        int Id PK
        string ApplicationUserId FK
        string FullName
        string Specialties
        string Phone
        bool IsActive
    }

    VeterinarianService {
        int VeterinarianId PK,FK
        int ClinicServiceId PK,FK
    }

    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
        bool IsAvailable
    }

    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoUrl
    }

    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        date AdministeredDate
        date NextDoseDate
        string Notes
    }

    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ClinicServiceId FK
        datetime StartTime
        datetime EndTime
        int DurationMinutes
        decimal Fee
        int Status
        string CustomerNotes
        string ExaminationNotes
    }
```

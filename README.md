# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (PatiDost VetKlinik)

- **Proje Başlığı:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası, Adı Soyadı:** B241210098 - Umut Can Gökhan
- **Ders Grubu:** 1A
- **GitHub Bağlantısı:** https://github.com/umutcangokhan/web-problamlama-devi

---

## 1. Proje Tanıtımı

Bu proje, Sakarya Üniversitesi Web Programlama dersi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** mimarisi kullanılarak geliştirilmiş kapsamlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Uygulama; kliniğin çalışma saatlerini, sunduğu hizmetleri (işlem süresi ve ücretleriyle), veteriner hekimlerin uzmanlık alanları ile haftalık müsaitlik saatlerini, hayvan sahiplerinin evcil hayvanlarını, geçmiş/yaklaşan aşı takvimini ve çakışma kontrollü online randevu süreçlerini tek bir çatı altında yönetmektedir.

Mimari açıdan tüm iş kuralları **ortak servis katmanında (`Services/`)** toplanmıştır; böylece **MVC Web Arayüzü**, **LINQ destekli REST API (`Controllers/Api/`)** ve yapay zekâ asistanlarının bağlandığı **MCP Sunucusu (`Mcp/`)** kod tekrarı olmaksızın birebir aynı iş kurallarını ve yetki kontrollerini çalıştırır.

### Öne Çıkan Özellikler
- **Rol Bazlı Yetkilendirme (ASP.NET Core Identity):** `Admin`, `Veteriner` ve `Uye` (Hayvan Sahibi) olmak üzere 3 rol ve IDOR koruması (üye URL'den ID değiştirerek başka üyenin hayvanını veya randevusunu göremez; `403 Forbidden` döner).
- **Hizmet Süresi Dahil Akıllı Çakışma Kontrolü:** Randevu oluşturulurken klinik çalışma saati, hekimin hizmeti verebilme yetkisi, hekim müsaitlik aralığı ve seçilen hizmetin dakika cinsinden süresi (`DurationMinutes`) hesaba katılarak mevcut randevularla çakışma kontrolü yapılır.
- **Randevu Onay & Muayene Notu Akışı:** Randevular `Bekliyor` durumunda oluşur; ilgili veteriner hekim veya Admin onaylar/reddeder ve tamamlanan randevulara hekim muayene notu girer.
- **Çift Taraflı Doğrulama (Validation):** Hem istemci tarafında (`jQuery Validation Unobtrusive`) hem sunucu tarafında (`ModelState.IsValid` + iş kuralı servisi) tam doğrulama uygulanmıştır.

---

## 2. Kullanılan Teknolojiler ve Kurulum

### Teknolojiler
- **Framework & Dil:** ASP.NET Core MVC (`.NET 10.0 LTS`), C#
- **Veritabanı & ORM:** SQLite (`vetklinik.db`), Entity Framework Core (Code First, Migration), LINQ
- **Kimlik Doğrulama:** ASP.NET Core Identity + Kişisel Bearer `McpApiKey` Şeması
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (Resmî MCP C# SDK)
- **Arayüz (Front-End):** HTML5, CSS3, Bootstrap 5, Bootstrap Icons, JavaScript (`fetch` API), jQuery

### Çalıştırma Adımları
```bash
git clone https://github.com/umutcangokhan/web-problamlama-devi.git
cd web-problamlama-devi
dotnet restore
dotnet run
```
> Uygulama ilk kez çalıştığında bekleyen EF Core Migration'ları otomatik uygular, `vetklinik.db` veritabanını oluşturur ve başlangıç rollerini/örnek kayıtları yükler.

### Hazır Test Hesapları
| Rol | E-Posta | Şifre | Yetki Özeti |
| :--- | :--- | :--- | :--- |
| **Admin** | `b241210098@sakarya.edu.tr` | `sau` | Tüm CRUD işlemleri, klinik saatleri, randevu yönetimi ve LINQ ciro raporu |
| **Veteriner** | `ayse.yilmaz@vetklinik.com` | `vet123` | Kendisine atanan randevuları onaylama/reddetme ve muayene notu girme |
| **Veteriner** | `mehmet.kaya@vetklinik.com` | `vet123` | Kendisine atanan randevuları onaylama/reddetme ve muayene notu girme |
| **Üye** | `ali.demir@ornek.com` | `uye123` | Evcil hayvanları (*Pamuk*, *Karabaş*), aşı takvimi, online randevu ve MCP anahtarı |

---

## 3. Veritabanı Modeli (ER Diyagramı)

Veritabanı **Code-First** yaklaşımıyla tasarlanmış olup;
- `ApplicationUser` ile `Pet` arasında **1-N** (bir üyenin birden fazla evcil hayvanı),
- `ApplicationUser` ile `Veterinarian` arasında **1-0..1** (hekimin kullanıcı giriş hesabı),
- `Veterinarian` ile `ClinicService` arasında `VeterinarianService` ara tablosu üzerinden **Çoka-Çok (N-N)**,
- `Veterinarian` ile `VeterinarianAvailability` arasında **1-N**,
- `Pet` ile `VaccinationRecord` ve `Appointment` arasında **1-N** ilişkileri kurulmuştur.
- Geçmiş ciro ve kayıt bütünlüğünü korumak adına `Appointment` tablosunda hizmetin randevu anındaki süresi (`DurationMinutes`) ve ücreti (`Fee`) ayrıca saklanmaktadır.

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

---

## 4. REST API Uçları ve Örnek İstek / Cevap

Tüm REST API uçları `Controllers/Api/ClinicApiController.cs` altında tanımlanmış olup veritabanı Entity'leri yerine **DTO (`DTOs/`)** nesneleri ve standart HTTP durum kodları (`200`, `201`, `400`, `401`, `403`, `404`) döndürür. Ana sayfadaki canlı hekim filtreleme ve randevu alma ekranındaki boş saat seçici doğrudan bu API uçlarıyla haberleşir.

| Metot | Uç (Endpoint) | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinarians?specialty=...&serviceId=...` | Herkese Açık | LINQ ile uzmanlık ve hizmete göre hekimleri filtreler (`200 OK`) |
| `GET` | `/api/veterinarians/{id}` | Herkese Açık | Tek hekim DTO detayı (`200 OK` / `404 NotFound`) |
| `GET` | `/api/veterinarians/available?serviceId=1&date=2026-12-16` | Herkese Açık | Seçilen tarihte hizmeti verebilen müsait hekim ve boş saatleri döner (`200` / `400` / `404`) |
| `GET` | `/api/pets/{petId}/vaccinations` | Üye (Sahibi) / Vet / Admin | Evcil hayvanın geçmiş ve yaklaşan aşı takvimini döner (`200` / `403` / `404`) |
| `GET` | `/api/reports/service-revenue?startDate=...&endDate=...` | Sadece `Admin` | Hizmet türüne göre randevu sayısı ve ciro raporu (`200` / `401` / `403`) |
| `POST` | `/api/appointments` | `Uye` / `Admin` | Çakışma kontrolü yaparak yeni randevu oluşturur (`201 Created` / `400 BadRequest`) |

### Örnek REST API İsteği
```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-16 HTTP/1.1
Host: localhost:5180
Accept: application/json
```

### Örnek REST API Cevabı (`200 OK`)
```json
[
  {
    "veterinarianId": 2,
    "veterinarianName": "Op. Vet. Hekim Mehmet Kaya",
    "specialties": "Cerrahi, Diş Hekimliği, Egzotik Hayvan",
    "serviceId": 1,
    "serviceName": "Genel Muayene",
    "durationMinutes": 30,
    "price": 600.00,
    "date": "2026-12-16",
    "availableTimes": [
      "10:00", "10:30", "11:00", "11:30", "12:00", "12:30",
      "13:00", "13:30", "14:00", "14:30", "15:00", "15:30",
      "16:00", "16:30", "17:00", "17:30"
    ]
  },
  {
    "veterinarianId": 1,
    "veterinarianName": "Uzm. Vet. Hekim Ayşe Yılmaz",
    "specialties": "Küçük Hayvan, Dahiliye, Dermatoloji",
    "serviceId": 1,
    "serviceName": "Genel Muayene",
    "durationMinutes": 30,
    "price": 600.00,
    "date": "2026-12-16",
    "availableTimes": [
      "09:00", "09:30", "10:00", "10:30", "11:00", "11:30",
      "12:00", "12:30", "13:00", "13:30", "14:00", "14:30",
      "15:00", "15:30", "16:00", "16:30"
    ]
  }
]
```

---

## 5. Yapay Zekâ Entegrasyonu — MCP (Model Context Protocol) Sunucusu

Uygulama, `ModelContextProtocol.AspNetCore` SDK'sı kullanılarak `/mcp` adresinde yetkilendirmeli bir **Streamable HTTP / SSE MCP Sunucusu** barındırır.

### Güvenlik ve Yetkilendirme
- `/mcp` ucu `.RequireAuthorization()` ile korunmaktadır; anahtarsız istekler `401 Unauthorized` ile reddedilir.
- Sisteme giriş yapan her kullanıcı sağ üstteki **Profilim (`Account/Profile`)** sayfasından kendisine özel `Authorization: Bearer mcp-...` erişim anahtarını kopyalayabilir.
- `McpApiKeyAuthHandler` bu anahtarı doğrulayarak `HttpContext.User` kimliğini oluşturur ve MCP araçları **yalnızca o kullanıcıya ait** hayvan ve randevu verilerini döndürür.

### Sunulan MCP Araçları (`Mcp/VetKlinikMcpTools.cs`)
1. **`uygun_saatler(hizmetId, tarih)`** *(Okuma Aracı)*: Seçilen hizmetin süresini, klinik çalışma saatlerini ve hekim müsaitlik/randevu durumunu kontrol ederek o gün boş olan hekim ve saatleri listeler.
2. **`asi_takvimi(hayvanAdi)`** *(Okuma Aracı)*: Kullanıcının belirtilen isimdeki evcil hayvanının (ör. `"Pamuk"`) geçmiş aşılarını, gelecek tekrar doz tarihlerini ve kaç gün kaldığını döner.
3. **`randevu_olustur(evcilHayvanId, hizmetId, veterinerId, baslangicTarihSaat, sikayetNotu)`** *(Veri Yazan Araç)*: Ortak `IAppointmentService` üzerinden çakışma kontrolü yaparak `"Bekliyor"` durumunda randevu oluşturur; çakışma veya kapalı saat varsa nedenini detaylı açıklar.
4. **`hizmet_ve_hayvanlarim()`** *(Yardımcı Keşif Aracı)*: Kliniğin aktif hizmet listesini ve yalnızca ilgili kullanıcıya ait evcil hayvanları/randevuları döner.

### Entegre MCP İstemcisi ve Harici Araçlarla (MCP Inspector / VS Code) Test Etme
- **Uygulama İçi Canlı MCP İstemcisi:** Sisteme giriş yaptıktan sonra sağ üstteki **Profilim (`Account/Profile`)** sayfasında yer alan **Canlı MCP İstemci Konsolu**, kişisel `Authorization: Bearer mcp-...` anahtarınızla doğrudan `/mcp` ucuna gerçek MCP JSON-RPC 2.0 (`initialize`, `tools/list`, `tools/call`) istekleri gönderir:

![MCP İstemcisi Araç Çağrısı](docs/screenshots/mcp-client-call.png)

- **MCP Inspector ile Harici Bağlantı:**
  1. Uygulamayı `dotnet run` ile başlatın ve **Profilim** sayfasından `Bearer mcp-...` anahtarınızı kopyalayın.
  2. `npx @modelcontextprotocol/inspector` komutuyla MCP Inspector'ı açın, Transport olarak **Streamable HTTP**, URL olarak `http://localhost:<PORT>/mcp` ve Header olarak `Authorization: Bearer <ANAHTAR>` girip bağlanın.

---

## 6. Uygulama Ekran Görüntüleri

### Ana Sayfa, Klinik Çalışma Saatleri ve Canlı REST API Hekim Filtreleme
![Ana Sayfa](docs/screenshots/home.png)

### Admin Yönetim Paneli ve LINQ Hizmet Ciro Raporu
![Admin Yönetim Paneli](docs/screenshots/admin-dashboard.png)

### Evcil Hayvan Hasta Dosyası, Aşı Takvimi ve Hekim Muayene Notu
![Evcil Hayvan Detayı ve Aşı Takvimi](docs/screenshots/pet-details.png)

### Online Randevu Alma ve REST API Canlı Müsait Saat Seçici
![Online Randevu Alma](docs/screenshots/appointment-create.png)


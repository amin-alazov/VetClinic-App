# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası, Adı Soyadı:** B231210576 - AMIN ALAZOVI
- **Ders Grubu:** 1.A
- **GitHub Bağlantısı:** https://github.com/amin-alazov/VetClinic-App

---

## İçindekiler

1. [Proje Tanımı](#1-proje-tanımı)
2. [Teknoloji Yığını](#2-teknoloji-yığını)
3. [Mimari Yapı](#3-mimari-yapı)
4. [Veritabanı Modeli (ER Diyagramı)](#4-veritabanı-modeli-er-diyagramı)
5. [Roller ve Yetkilendirme](#5-roller-ve-yetkilendirme)
6. [Ekran Görüntüleri](#6-ekran-görüntüleri)
7. [REST API Uç Noktaları](#7-rest-api-uç-noktaları)
8. [MCP (Model Context Protocol) Sunucusu](#8-mcp-model-context-protocol-sunucusu)
9. [Kurulum ve Çalıştırma](#9-kurulum-ve-çalıştırma)
10. [Test Hesapları](#10-test-hesapları)

---

## 1. Proje Tanımı

**PatiVet Sakarya**, Sakarya Üniversitesi **Web Programlama (2026-2027 Güz Dönemi)** dersi kapsamında geliştirilmiş, **ASP.NET Core MVC (.NET 10 LTS)** tabanlı bir veteriner kliniği randevu ve hasta takip sistemidir.

Sistem tek bir kliniğin aşağıdaki süreçlerini yönetir:

- **Klinik ve hizmet yönetimi:** Çalışma saatleri, randevu aralığı ve süre/ücret bilgisiyle hizmetler (Genel Muayene, Aşı, Diş Taşı Temizliği, Kısırlaştırma, Tıraş ve Bakım, Egzotik Hayvan Muayenesi).
- **Veteriner hekim yönetimi:** Hekim profilleri, uzmanlık alanları (M:N), verebildiği hizmetler (M:N) ve haftalık mesai takvimi (klinik saatleri dışına çıkamaz).
- **Evcil hayvan takibi:** Üyeler birden fazla hayvan kaydeder; her hayvanın fotoğraflı **Elektronik Sağlık Karnesi**, aşı geçmişi ve muayene notları tutulur.
- **Aşı takvimi:** Yapılan/sonraki doz tarihleri, 30 gün içinde yaklaşan ve geciken aşı göstergeleri.
- **Akıllı randevu sistemi:** Hizmet süresi + hekim mesaisi + mevcut randevular dikkate alınarak çakışmasız boş saat hesaplama. Randevular `Bekliyor` durumunda oluşturulur; hekim veya yönetici tarafından `Onaylandi` / `Reddedildi` / `Tamamlandi` durumlarına alınır. Çakışma kontrolü `Serializable` transaction içinde `S1 < E2 ∧ S2 < E1` formülü ile yapılır; fiyat ve süre randevu anında kopyalanır (snapshot).
- **Raporlama:** LINQ `GroupBy` ile hizmet bazlı ciro ve hekim bazlı iş yükü raporları.
- **REST API:** DTO tabanlı JSON uç noktaları (müsaitlik, aşı takvimi, randevu oluşturma, raporlar, JWT token).
- **Yapay zekâ entegrasyonu:** `ModelContextProtocol.AspNetCore` ile JWT korumalı **MCP sunucusu** (`/mcp`) ve 5 araç; Claude Desktop, VS Code veya MCP Inspector gibi istemciler klinik servislerini doğrudan çağırabilir.

## 2. Teknoloji Yığını

| Katman | Teknoloji |
|---|---|
| Backend | ASP.NET Core MVC, **.NET 10.0 LTS**, C# |
| ORM | Entity Framework Core 10 (Code First, Migrations), LINQ |
| Veritabanı | **PostgreSQL 18** (`Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4`) |
| Kimlik Doğrulama | ASP.NET Core Identity (Cookie) + **JWT Bearer** (`/mcp` ve API istemcileri için) |
| Yapay Zekâ | `ModelContextProtocol.AspNetCore 2.4.1` (Streamable HTTP) |
| Frontend | Razor Views, Bootstrap 5, Bootstrap Icons, JavaScript (Fetch API) |

## 3. Mimari Yapı

Projenin temel tasarım kararı, **tüm iş kurallarının tek bir ortak servis katmanında** (`Services/`) bulunmasıdır. MVC controller'ları, REST API controller'ları ve MCP araçları **aynı servis metotlarını** çağırır; hiçbiri `DbContext`'e doğrudan erişmez. Böylece bir randevu web arayüzünden, API'den veya yapay zekâ asistanından oluşturulsa da **aynı doğrulama ve çakışma kuralları** uygulanır.

```mermaid
flowchart TD
    U["Tarayıcı (Üye / Veteriner / Admin)"] -->|Cookie| MVC["MVC Controllers + Razor Views"]
    JS["JavaScript (Fetch)"] -->|Cookie| API["REST API Controllers (/api/*)"]
    EXT["Harici API İstemcisi"] -->|JWT Bearer| API
    AI["MCP İstemcisi (Claude / VS Code / Inspector)"] -->|JWT Bearer| MCP["MCP Sunucusu (/mcp) - VetClinicMcpTools"]

    MVC --> SVC
    API --> SVC
    MCP --> SVC

    subgraph SVC["Ortak Servis Katmanı (Services/)"]
        S1["IAppointmentService"]
        S2["IPetService"]
        S3["IVaccinationService"]
        S4["IServiceCatalogService"]
        S5["IVeterinarianService"]
        S6["IReportService"]
    end

    SVC --> EF["ApplicationDbContext (EF Core 10)"]
    EF --> DB[("PostgreSQL 18 - vetclinic_db")]
```

**Klasör yapısı:**

```text
VetClinicApp/
├── Constants/            # Roller (Admin, Veteriner, Üye)
├── Entities/             # Domain varlıkları
├── Data/                 # DbContext, Migrations, DbInitializer (seed)
├── DTOs/                 # REST API ve MCP veri transfer nesneleri
├── Models/               # ViewModel'ler
├── Services/
│   ├── Common/           # ServiceResult, JwtSigningKeyProvider
│   ├── Interfaces/       # Servis sözleşmeleri
│   └── Implementations/  # İş kuralları
├── Controllers/          # MVC controller'ları
├── Controllers/Api/      # REST API controller'ları
├── McpTools/             # MCP araçları
├── Views/                # Razor görünümleri
└── wwwroot/              # CSS, JS, yüklenen fotoğraflar
```

## 4. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ Pets : "sahibidir"
    AspNetUsers ||--o| Veterinarians : "hekim profili"
    Veterinarians ||--o{ VeterinarianSpecialties : ""
    Specialties ||--o{ VeterinarianSpecialties : ""
    Veterinarians ||--o{ VeterinarianServices : ""
    Services ||--o{ VeterinarianServices : ""
    Veterinarians ||--o{ VeterinarianAvailabilities : "haftalık mesai"
    Pets ||--o{ VaccinationRecords : "aşı geçmişi"
    Veterinarians |o--o{ VaccinationRecords : "uygular"
    Pets ||--o{ Appointments : ""
    Veterinarians ||--o{ Appointments : ""
    Services ||--o{ Appointments : ""

    AspNetUsers {
        string Id PK
        string Email
        string FullName
        datetime CreatedAt
    }
    ClinicSettings {
        int Id PK
        string Name
        string Address
        string Phone
        time OpeningTime
        time ClosingTime
        int SlotIntervalMinutes
    }
    Services {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    Specialties {
        int Id PK
        string Name UK
        string Description
    }
    Veterinarians {
        int Id PK
        string UserId FK
        string FullName
        string Title
        string Biography
        string PhotoUrl
        bool IsActive
    }
    VeterinarianSpecialties {
        int VeterinarianId PK
        int SpecialtyId PK
    }
    VeterinarianServices {
        int VeterinarianId PK
        int ServiceId PK
    }
    VeterinarianAvailabilities {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
        bool IsWorkingDay
    }
    Pets {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        string Gender
        date BirthDate
        decimal WeightKg
        string MicrochipNumber
        string PhotoUrl
    }
    VaccinationRecords {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        string VaccineName
        date AdministeredDate
        date NextDoseDate
        string Notes
    }
    Appointments {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime StartDateTime
        datetime EndDateTime
        int DurationMinutes
        decimal Price
        string Status
        string OwnerNotes
        string RejectionReason
        string ExaminationNote
    }
```

> `Appointments.Status` değerleri: `Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `IptalEdildi`. Identity tabloları (`AspNetRoles`, `AspNetUserRoles` vb.) diyagramda sadeleştirilmiştir.

## 5. Roller ve Yetkilendirme

| Rol | Yetkiler |
|---|---|
| **Admin** | Klinik ayarları, hizmet ve uzmanlık CRUD, hekim ekleme/düzenleme/mesai planlama, tüm randevuları onaylama/reddetme, raporlar |
| **Veteriner** | Kendi takvimi, kendisine ait randevuları onaylama/reddetme/tamamlama, muayene notu yazma, aşı kaydı ekleme |
| **Üye** | Kendi evcil hayvanlarını yönetme, sağlık karnesi görüntüleme, randevu alma/iptal etme, MCP asistanı kullanma |

Güvenlik önlemleri: rol bazlı `[Authorize]`, tüm sorgularda **sahiplik kontrolü (anti-IDOR)** — bir üye başka bir üyenin hayvanını göremez (`403`), ViewModel ile **overposting** koruması, `[ValidateAntiForgeryToken]`, güvenli fotoğraf yükleme (uzantı + boyut kontrolü), `/api/*` için gerçek `401/403` durum kodları. JWT imzalama anahtarı **Git'e eklenmez** (user-secrets / ortam değişkeni ya da `%LOCALAPPDATA%` altında otomatik üretilen anahtar).

## 6. Ekran Görüntüleri

| Ana Sayfa | Admin Yönetim Paneli (`/Admin`) |
|---|---|
| ![Ana Sayfa](docs/screenshots/01_ana_sayfa.png) | ![Admin Yönetim Paneli](docs/screenshots/09_admin_paneli.png) |

| Elektronik Sağlık Karnesi (Üye) | Canlı Randevu Oluşturma (Üye – REST API) |
|---|---|
| ![Sağlık Karnesi](docs/screenshots/02_saglik_karnesi.png) | ![Randevu Oluştur](docs/screenshots/03_randevu_olustur.png) |

| Veteriner Hekim Randevu Takvimi | Admin – Hizmet Yönetimi (CRUD) |
|---|---|
| ![Veteriner Randevular](docs/screenshots/06_veteriner_randevular.png) | ![Hizmetler](docs/screenshots/08_admin_hizmetler.png) |

| Admin – Finansal ve İş Yükü Raporları | MCP Konsolu – `asi_takvimi` (`POST /mcp`) |
|---|---|
| ![Raporlar](docs/screenshots/07_admin_raporlar.png) | ![MCP Aşı Takvimi](docs/screenshots/04_mcp_asi_takvimi.png) |

| MCP Konsolu – `uygun_saatler` (`POST /mcp`) | |
|---|---|
| ![MCP Uygun Saatler](docs/screenshots/05_mcp_uygun_saatler.png) | |

## 7. REST API Uç Noktaları

Tüm `/api/*` uç noktaları Entity yerine **DTO** döndürür ve **Dual Auth** mimarisi sayesinde hem tarayıcı **Identity Cookie** oturumunu hem de harici istemcilerden gelen **`Authorization: Bearer <JWT>`** başlığını kabul eder.

| Metot | Uç Nokta | Yetki | Açıklama |
|---|---|---|---|
| `POST` | `/api/auth/token` | Anonim | E-posta/şifre ile JWT Bearer token alır |
| `POST` | `/api/auth/session-token` | Cookie / JWT | Giriş yapmış kullanıcı için JWT üretir (MCP konsolu) |
| `GET` | `/api/veterinarians?specialtyId=&serviceId=&q=` | Anonim | Veteriner hekimleri uzmanlık, hizmet ve anahtar kelimeye göre LINQ ile filtreler |
| `GET` | `/api/veterinarians/{id}` | Anonim | Hekim profili ve 7 günlük çalışma saatleri |
| `GET` | `/api/availability/services` | Anonim | Aktif hizmet listesi |
| `GET` | `/api/availability?serviceId=&date=` | Anonim | Hizmeti verebilen hekimler ve çakışmasız boş saatler |
| `GET` | `/api/pets/{petId}/vaccinations?upcomingOnly=` | Giriş gerekli (sahip / hekim / admin) | Hayvanın aşı takvimi (Anti-IDOR korumalı) |
| `GET` | `/api/appointments/{id}` | Giriş gerekli | Randevu detayı (sahiplik kontrollü) |
| `POST` | `/api/appointments` | Üye, Admin | Yeni randevu (`Bekliyor`) |
| `GET` | `/api/reports/clinic-summary?from=&to=` | Admin | Hizmet bazlı ciro ve hekim iş yükü raporu (`LINQ GroupBy`) |

### Örnek 0 — Veteriner Hekimleri LINQ ile Filtreleme

```http
GET /api/veterinarians?serviceId=3
```

```json
[
  {
    "id": 2,
    "fullName": "Vet. Hekim Zeynep Kaya",
    "title": "Diş Sağlığı ve Dermatoloji Hekimi",
    "phone": "+90 555 200 10 02",
    "isActive": true,
    "specialties": [ "Dermatoloji ve Bakım", "Diş ve Ağız Sağlığı", "Küçük Hayvan Hekimliği" ],
    "services": [ "Aşı Uygulaması ve Kontrol", "Diş Taşı Temizliği", "Genel Muayene", "Tıraş ve Medikal Bakım" ],
    "workingDaysCount": 6
  }
]
```

### Örnek 1 — JWT Token Alma

```http
POST /api/auth/token
Content-Type: application/json

{ "email": "uye@sakarya.edu.tr", "password": "sau123" }
```

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "tokenType": "Bearer",
  "expiresAtUtc": "2026-12-10T14:14:30Z",
  "email": "uye@sakarya.edu.tr",
  "fullName": "Elif Arslan",
  "roles": [ "Üye" ]
}
```

### Örnek 2 — Uygun Hekim ve Saatler

```http
GET /api/availability?serviceId=3&date=2026-12-16
```

```json
{
  "serviceId": 3,
  "serviceName": "Diş Taşı Temizliği",
  "durationMinutes": 60,
  "price": 1850.00,
  "date": "2026-12-16",
  "dayNameTr": "Çarşamba",
  "veterinarians": [
    {
      "veterinarianId": 2,
      "fullName": "Vet. Hekim Zeynep Kaya",
      "title": "Diş Sağlığı ve Dermatoloji Hekimi",
      "specialties": [ "Dermatoloji ve Bakım", "Diş ve Ağız Sağlığı", "Küçük Hayvan Hekimliği" ],
      "isWorkingOnDate": true,
      "workingHours": "09:00 – 18:00",
      "availableSlots": [
        { "startDateTime": "2026-12-16T09:00:00", "endDateTime": "2026-12-16T10:00:00", "startTime": "09:00", "displayRange": "09:00 – 10:00" },
        { "startDateTime": "2026-12-16T09:30:00", "endDateTime": "2026-12-16T10:30:00", "startTime": "09:30", "displayRange": "09:30 – 10:30" }
      ]
    }
  ]
}
```

### Örnek 3 — Aşı Takvimi

```http
GET /api/pets/1/vaccinations?upcomingOnly=true
Cookie: .AspNetCore.Identity.Application=...
```

```json
[
  {
    "id": 1,
    "petId": 1,
    "petName": "Pamuk",
    "vaccineName": "Karma Aşı (FVRCP)",
    "administeredDate": "2026-06-02",
    "nextDoseDate": "2026-12-20",
    "daysUntilNextDose": 11,
    "statusLabel": "Yaklaşıyor (11 gün kaldı)",
    "veterinarianName": "Vet. Hekim Zeynep Kaya",
    "notes": "Aşı sonrası reaksiyon gözlenmedi. Rapel dozu yaklaşıyor."
  },
  {
    "id": 2,
    "petId": 1,
    "petName": "Pamuk",
    "vaccineName": "Kuduz Aşısı",
    "administeredDate": "2026-09-02",
    "nextDoseDate": "2027-09-02",
    "daysUntilNextDose": 267,
    "statusLabel": "Planlandı",
    "veterinarianName": "Uzm. Vet. Hekim Ahmet Yılmaz",
    "notes": "Yıllık koruyucu kuduz aşısı uygulandı."
  }
]
```

Başka bir üyenin hayvanı istendiğinde: `403 Forbidden` + `ProblemDetails` (`"title": "Erişim Engellendi"`).

### Örnek 4 — Randevu Oluşturma

```http
POST /api/appointments
Content-Type: application/json

{
  "petId": 1,
  "serviceId": 3,
  "veterinarianId": 2,
  "startDateTime": "2026-12-16T10:30:00",
  "ownerNotes": "Diş eti kızarıklığı var."
}
```

`201 Created`:

```json
{
  "id": 7,
  "petId": 1,
  "petName": "Pamuk",
  "serviceId": 3,
  "serviceName": "Diş Taşı Temizliği",
  "veterinarianId": 2,
  "veterinarianName": "Vet. Hekim Zeynep Kaya",
  "startDateTime": "2026-12-16T10:30:00",
  "endDateTime": "2026-12-16T11:30:00",
  "durationMinutes": 60,
  "price": 1850.00,
  "status": "Bekliyor",
  "ownerNotes": "Diş eti kızarıklığı var.",
  "examinationNote": null
}
```

Çakışan saat için `400 Bad Request`:

```json
{
  "title": "Randevu İşlemi Başarısız",
  "status": 400,
  "detail": "'Vet. Hekim Zeynep Kaya' hekiminin 16.12.2026 10:30–11:30 saatleri arasında başka bir randevusu bulunmaktadır."
}
```

### Örnek 5 — Klinik Raporu (Admin)

```http
GET /api/reports/clinic-summary
```

```json
{
  "fromDate": null,
  "toDate": null,
  "totalAppointments": 3,
  "completedAppointments": 1,
  "pendingAppointments": 1,
  "activePetsCount": 3,
  "upcomingVaccinations30Days": 1,
  "totalRealizedRevenue": 650.00,
  "totalProjectedRevenue": 2500.00,
  "revenueByService": [
    { "serviceId": 3, "serviceName": "Diş Taşı Temizliği", "totalAppointments": 1, "completedCount": 0, "approvedCount": 1, "pendingCount": 0, "realizedRevenue": 0.00, "projectedRevenue": 1850.00 },
    { "serviceId": 1, "serviceName": "Genel Muayene", "totalAppointments": 2, "completedCount": 1, "approvedCount": 0, "pendingCount": 1, "realizedRevenue": 650.00, "projectedRevenue": 650.00 }
  ],
  "workloadByVeterinarian": [
    { "veterinarianId": 1, "fullName": "Uzm. Vet. Hekim Ahmet Yılmaz", "title": "Cerrahi ve İç Hastalıkları Uzmanı", "totalAppointments": 2, "completedCount": 1, "totalMinutesBooked": 60, "realizedRevenue": 650.00 },
    { "veterinarianId": 2, "fullName": "Vet. Hekim Zeynep Kaya", "title": "Diş Sağlığı ve Dermatoloji Hekimi", "totalAppointments": 1, "completedCount": 0, "totalMinutesBooked": 60, "realizedRevenue": 0.00 }
  ]
}
```

> Rapor değerleri veritabanındaki örnek verilere göre değişir; yukarıdaki dizi alanları kısaltılmıştır.

## 8. MCP (Model Context Protocol) Sunucusu

Uygulama, `ModelContextProtocol.AspNetCore 2.4.1` paketi ile **Streamable HTTP** üzerinden bir MCP sunucusu sunar:

- **Uç nokta:** `POST http://localhost:5150/mcp`
- **Kimlik doğrulama:** `Authorization: Bearer <JWT>` (token yoksa `401 Unauthorized`)
- **Oturum modu:** `StatefulForInitializeClients` — hem yeni durumsuz (`2026-07-28`) hem de `initialize` kullanan eski istemciler desteklenir.
- **Kullanıcı kimliği:** Araçlar `ClaimsPrincipal` üzerinden JWT'deki kullanıcıyı alır; bu parametre `inputSchema`'da **görünmez**, yani yapay zekâ başka bir kullanıcı adına işlem yapamaz.
- Araçlar, MVC ve REST API ile **aynı servis metotlarını** çağırır (`IAppointmentService.CreateAsync`, `IVaccinationService.GetScheduleByPetNameAsync` vb.).

### Araçlar

| Araç | Parametreler | Açıklama |
|---|---|---|
| `hizmetleri_listele` | — | Aktif hizmetler, ID, süre ve ücret |
| `hayvanlarimi_listele` | — | Giriş yapan kullanıcının kendi hayvanları |
| `uygun_saatler` | `hizmetId: int`, `tarih: "YYYY-MM-DD"` | Hizmeti veren hekimler ve çakışmasız boş saatler |
| `asi_takvimi` | `hayvanAdi: string` | Hayvanın aşı geçmişi ve en yakın sonraki aşı |
| `randevu_olustur` | `evcilHayvanId`, `hizmetId`, `veterinerHekimId`, `baslangicZamani`, `sikayetNotu?` | Çakışma kontrolüyle `Bekliyor` randevu oluşturur |

### Token Alma ve İstemci Yapılandırması

1. Siteye giriş yapın ve üst menüden **MCP Asistan** sayfasını açın (`/McpAssistant`); JWT token burada gösterilir ve kopyalanabilir. Alternatif olarak `POST /api/auth/token` kullanılabilir.
2. MCP istemcisine (Claude Desktop, VS Code, MCP Inspector) şu yapılandırmayı ekleyin:

```json
{
  "mcpServers": {
    "pativet-sakarya": {
      "type": "http",
      "url": "http://localhost:5150/mcp",
      "headers": {
        "Authorization": "Bearer <JWT_TOKEN>"
      }
    }
  }
}
```

### Canlı MCP Çağrısı Örnekleri

**Soru:** *"Pamuk'un bir sonraki aşısı ne zaman?"* → `asi_takvimi`

```json
{
  "jsonrpc": "2.0",
  "id": 4,
  "method": "tools/call",
  "params": {
    "name": "asi_takvimi",
    "arguments": { "hayvanAdi": "Pamuk" },
    "_meta": {
      "io.modelcontextprotocol/protocolVersion": "2026-07-28",
      "io.modelcontextprotocol/clientCapabilities": {}
    }
  }
}
```

Araç çıktısı (`result.content[0].text`):

```json
{
  "basarili": true,
  "hayvanAdi": "Pamuk",
  "toplamAsiKaydi": 2,
  "siradakiEnYakinAsi": {
    "asiAdi": "Karma Aşı (FVRCP)",
    "sonrakiDozTarihi": "2026-12-20",
    "kalanGun": 11
  },
  "tumAsiKayitlari": [
    { "asiId": 2, "asiAdi": "Kuduz Aşısı", "yapildigiTarih": "2026-09-02", "sonrakiDozTarihi": "2027-09-02", "kalanGun": 267, "uygulayanHekim": "Uzm. Vet. Hekim Ahmet Yılmaz", "notlar": "Yıllık koruyucu kuduz aşısı uygulandı." },
    { "asiId": 1, "asiAdi": "Karma Aşı (FVRCP)", "yapildigiTarih": "2026-06-02", "sonrakiDozTarihi": "2026-12-20", "kalanGun": 11, "uygulayanHekim": "Vet. Hekim Zeynep Kaya", "notlar": "Aşı sonrası reaksiyon gözlenmedi. Rapel dozu yaklaşıyor." }
  ]
}
```

Başka bir üyeye ait hayvan (`"hayvanAdi": "Boncuk"`) sorulduğunda:

```json
{ "basarili": false, "hata": "Hesabınıza kayıtlı 'Boncuk' isimli bir evcil hayvan bulunamadı." }
```

**Soru:** *"16 Aralık'ta diş taşı temizliği için boş saat var mı?"* → `uygun_saatler` (`hizmetId: 3`, `tarih: "2026-12-16"`)

```json
{
  "basarili": true,
  "hizmetId": 3,
  "hizmetAdi": "Diş Taşı Temizliği",
  "sureDakika": 60,
  "ucretTL": 1850.00,
  "tarih": "2026-12-16",
  "gun": "Çarşamba",
  "hekimler": [
    {
      "hekimId": 2,
      "hekimAdi": "Vet. Hekim Zeynep Kaya",
      "gorevdeMi": true,
      "calismaSaatleri": "09:00 – 18:00",
      "bosRandevuSaatleri": [ "09:00", "09:30", "10:00", "10:30", "11:00", "...", "17:00" ]
    }
  ]
}
```

**Randevu oluşturma** → `randevu_olustur` (`evcilHayvanId: 1`, `hizmetId: 3`, `veterinerHekimId: 2`, `baslangicZamani: "2026-12-16T10:30"`)

```json
{
  "basarili": true,
  "mesaj": "Randevu talebi başarıyla 'Bekliyor' durumunda oluşturuldu.",
  "randevu": { "randevuId": 7, "evcilHayvan": "Pamuk", "hizmet": "Diş Taşı Temizliği", "hekim": "Vet. Hekim Zeynep Kaya", "baslangic": "2026-12-16 10:30", "bitis": "2026-12-16 11:30", "sureDakika": 60, "ucretTL": 1850.00, "durum": "Bekliyor" }
}
```

Aynı hekime `11:00` için ikinci istek (çakışma):

```json
{ "basarili": false, "hata": "'Vet. Hekim Zeynep Kaya' hekiminin 16.12.2026 10:30–11:30 saatleri arasında başka bir randevusu bulunmaktadır." }
```

## 9. Kurulum ve Çalıştırma

**Gereksinimler:** .NET 10 SDK, PostgreSQL (16+).

```powershell
git clone https://github.com/amin-alazov/VetClinic-App.git
cd VetClinic-App

# 1) Bağlantı dizesini ayarlayın (appsettings.json -> ConnectionStrings:DefaultConnection)
#    Örnek: Host=localhost;Port=5432;Database=vetclinic_db;Username=postgres;Password=<şifre>
#    Şifreyi Git'e eklememek için user-secrets önerilir:
dotnet user-secrets --project VetClinicApp set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=vetclinic_db;Username=postgres;Password=<şifre>"

# 2) Veritabanını oluşturun
dotnet tool install --global dotnet-ef
dotnet ef database update --project VetClinicApp

# 3) Uygulamayı çalıştırın (ilk açılışta roller, hesaplar ve örnek veriler otomatik eklenir)
dotnet run --project VetClinicApp --urls "http://localhost:5150"
```

Tarayıcıdan `http://localhost:5150` adresini açın. (İsteğe bağlı) JWT imzalama anahtarı: `dotnet user-secrets --project VetClinicApp set "Jwt:SigningKey" "<en az 32 karakter>"` — belirtilmezse yerel olarak otomatik üretilir.

## 10. Test Hesapları

| Rol | E-posta | Şifre |
|---|---|---|
| **Admin** | `b231210576@sakarya.edu.tr` | `sau` |
| Veteriner | `dr.ahmet@sakarya.edu.tr` | `sau123` |
| Veteriner | `dr.zeynep@sakarya.edu.tr` | `sau123` |
| Veteriner | `dr.emre@sakarya.edu.tr` | `sau123` |
| Üye (Pamuk 🐱, Tarçın 🐶) | `uye@sakarya.edu.tr` | `sau123` |
| Üye (Boncuk 🐦) | `uye2@sakarya.edu.tr` | `sau123` |

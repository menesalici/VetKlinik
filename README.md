# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B251200300
- **Ad Soyad:** Muzaffer Enes Alıcıoğlu
- **Ders Grubu:** A Grubu (Dr. Öğr. Üyesi Baran Kaynak)
- **GitHub:** https://github.com/menesalici/VetKlinik

## Proje Hakkında

Web Programlama dersi proje ödevi. ASP.NET Core MVC (.NET 10) ile bir veteriner kliniği için
randevu ve hasta takip sistemi geliştirdim.

Özellikler:

- Klinik hizmetleri (muayene, aşı, kısırlaştırma vb.), süreleri ve ücretleri
- Veteriner hekimler, uzmanlık alanları ve müsaitlik saatleri
- Hayvan sahiplerinin üyeliği, evcil hayvan ve aşı kayıtları
- Çakışma kontrollü randevu sistemi ve onay mekanizması (Bekliyor / Onaylandı / Reddedildi)
- LINQ ile filtreleme yapan REST API
- Yapay zekâ asistanlarının kullanabileceği MCP sunucusu
- Admin, Veteriner ve Üye rolleri

## Kullanılan Teknolojiler

ASP.NET Core MVC, C#, Entity Framework Core (Code First), SQLite, ASP.NET Core Identity,
ModelContextProtocol.AspNetCore, Bootstrap 5, jQuery


## Kurulum ve Çalıştırma

```
git clone https://github.com/menesalici/VetKlinik.git
cd VetKlinik/VetKlinik
dotnet tool restore
dotnet run
```

Uygulama ilk açılışta migration'ları uygular ve örnek verileri (DbSeeder) ekler. Adres: http://localhost:5123

### Demo hesaplar (şifrelerin hepsi `sau`)

| Rol | E-posta |
|---|---|
| Admin | b251200300@sakarya.edu.tr |
| Veteriner | ayse.yilmaz@vetklinik.com, mehmet.kaya@vetklinik.com, zeynep.demir@vetklinik.com |
| Üye | uye@vetklinik.com (Pamuk ve Karabaş adlı hayvanları kayıtlı) |

## Roller ve Yetkiler

- **Admin:** Admin paneli; hizmet, uzmanlık, hekim (çalışma saatleriyle) ve klinik bilgisi CRUD; tüm randevuları görme, onaylama, reddetme, silme; API'de gelir raporu.
- **Veteriner:** "Hekim Paneli"nde sadece kendisine gelen randevuları görür, onaylar, gerekçeyle reddeder, muayene notu yazar.
- **Üye:** Kayıt sayfasından üye olur; kendi evcil hayvanları ve aşı kayıtları için CRUD, randevu alma / değiştirme / iptal etme, MCP anahtarı oluşturma.

Sahiplik kontrolü servis katmanında (`PetService`, `AppointmentService`) yapılıyor. Başka bir üyenin kaydının id'si
adres çubuğuna yazılırsa 404 dönüyor. Aynı servisler MVC sayfaları, REST API ve MCP sunucusu tarafından ortak kullanılıyor.

## Veritabanı (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibi"
    ApplicationUser ||--o| Veterinarian : "hekim hesabı"
    Pet ||--o{ Vaccination : "aşıları"
    Pet ||--o{ Appointment : "randevuları"
    Veterinarian ||--o{ Appointment : "randevuları"
    Service ||--o{ Appointment : "hizmet"
    Veterinarian ||--o{ VetAvailability : "çalışma saatleri"
    Veterinarian }o--o{ Specialty : "uzmanlık"
    Veterinarian }o--o{ Service : "verdiği hizmetler"

    ApplicationUser {
        string Id
        string FirstName
        string LastName
        string Email
    }
    Pet {
        int Id
        string Name
        string Species
        string Breed
        date BirthDate
        decimal Weight
        string OwnerId
    }
    Vaccination {
        int Id
        int PetId
        string VaccineName
        date DateGiven
        date NextDueDate
    }
    Service {
        int Id
        string Name
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    Specialty {
        int Id
        string Name
    }
    Veterinarian {
        int Id
        string UserId
        string Title
        bool IsActive
    }
    VetAvailability {
        int Id
        int VeterinarianId
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Appointment {
        int Id
        int PetId
        int ServiceId
        int VeterinarianId
        datetime StartTime
        int DurationMinutes
        decimal Price
        int Status
        string RejectReason
        string ExamNote
    }
    Clinic {
        int Id
        string Name
        string Address
        string Phone
        time OpenTime
        time CloseTime
    }
```

## Randevu Kuralları

- Randevu durumu ilk olarak **Bekliyor**; hekim veya admin **Onaylandı / Reddedildi** yapar, muayeneden sonra **Tamamlandı**, üye isterse **İptal**.
- Çakışma kontrolü: seçilen hekimin çalışma saatleri ve hizmet süresi dikkate alınır; aynı hekimde veya aynı hayvanda
  zaman aralığı çakışan (Bekliyor/Onaylandı) randevu varsa kayıt reddedilir.
- Geçmiş saate ve 60 günden ileriye randevu alınamaz. Boş saatler 15 dakikalık adımlarla jQuery/AJAX ile gösterilir.
- Doğrulama hem istemci (jQuery Validation) hem sunucu tarafında yapılır, mesajlar Türkçedir.

## REST API

LINQ ile filtreleme yapılıyor, cevaplarda DTO kullanılıyor. Durum kodları: 200, 201 (Location başlığıyla), 400 (ValidationProblem),
401, 403, 404. Tüm örnek istekler `VetKlinik/VetKlinik.http` dosyasında.

| Uç nokta | Yetki | Açıklama |
|---|---|---|
| `GET /api/services?search=&maxDuration=&maxPrice=` | Herkes | Hizmet listesi |
| `GET /api/veterinarians?specialtyId=&serviceId=&day=` | Herkes | Hekim listesi |
| `GET /api/veterinarians/available?serviceId=1&date=2026-12-21` | Herkes | O gün boş saati olan hekimler |
| `GET /api/veterinarians/{id}/slots?serviceId=1&date=2026-12-21` | Herkes | Hekimin boş saatleri |
| `GET /api/pets?species=Kedi` | Üye | Kendi hayvanları |
| `GET /api/pets/{id}/vaccinations?filter=upcoming&days=30` | Üye | Aşı takvimi (all/past/upcoming/overdue) |
| `GET /api/appointments?status=Pending&from=&to=&petId=` | Giriş yapan | Randevular |
| `POST /api/appointments` | Üye | Randevu oluşturur, 201 döner |
| `POST /api/appointments/{id}/cancel` | Üye | İptal |
| `GET /api/reports/services?from=&to=&vetId=` | Admin | Hizmet bazlı randevu sayısı ve gelir (GroupBy) |

Örnek:

```
POST /api/appointments
Content-Type: application/json

{ "petId": 1, "serviceId": 1, "veterinarianId": 1, "startTime": "2026-12-21T10:00:00", "ownerNote": "Kontrol" }

-> 201 Created, Location: /api/appointments/7
-> Çakışan saatte: 400 { "errors": { "startTime": ["Hekimin bu saatte başka bir randevusu var..."] } }
```

## MCP Sunucusu

`ModelContextProtocol.AspNetCore` paketiyle `/mcp` adresinde (Streamable HTTP) çalışıyor.

- **Yetkilendirme:** Üye, menüdeki **Asistan (MCP)** sayfasından kişisel erişim anahtarı oluşturur. İstemci
  `Authorization: Bearer <anahtar>` başlığıyla bağlanır. Anahtarın sadece SHA-256 özeti veritabanında tutulur, sayfadan iptal edilebilir.
  Anahtarsız / geçersiz istek 401, üye olmayan hesap 403 alır.
- **Araçlar sadece giriş yapan üyenin verisini döndürür** ve web/API ile aynı servis katmanını kullanır.

| Araç | Açıklama |
|---|---|
| `hizmetler` | Hizmetler, süre ve fiyat |
| `hayvanlarim` | Üyenin hayvanları |
| `asi_takvimi` | Yapılmış, yaklaşan, gecikmiş aşılar ve kalan gün |
| `uygun_saatler` | Gün ve hizmete göre boş hekim saatleri |
| `randevularim` | Üyenin randevuları |
| `randevu_olustur` | **Veri yazar** – yeni randevu (Bekliyor) |
| `randevu_iptal` | **Veri yazar** – randevu iptali |

Örnek istemci ayarı:

```json
{
  "mcpServers": {
    "vetklinik": {
      "type": "http",
      "url": "http://localhost:5123/mcp",
      "headers": { "Authorization": "Bearer <anahtarınız>" }
    }
  }
}
```

## Kaynakça

- ASP.NET Core belgeleri – https://learn.microsoft.com/aspnet/core
- Entity Framework Core belgeleri – https://learn.microsoft.com/ef/core
- ASP.NET Core Identity – https://learn.microsoft.com/aspnet/core/security/authentication/identity
- Model Context Protocol C# SDK – https://github.com/modelcontextprotocol/csharp-sdk
- Bootstrap 5 – https://getbootstrap.com, jQuery – https://jquery.com

**Yapay zekâ kullanımı:** Proje geliştirilirken Claude (Anthropic) yapay zekâ asistanından kod yazımı, hata ayıklama ve
test aşamalarında yardım alınmıştır.

## Ekran Görüntüleri

| Ana sayfa | Giriş | Kayıt |
|---|---|---|
| ![Ana sayfa](docs/anasayfa.png) | ![Giriş](docs/giris.png) | ![Kayıt](docs/kayit.png) |

REST API – hekim listesi ve uygun hekimler:

![API hekimler](docs/api-hekimler.png)
![API uygun hekimler](docs/api-uygun-hekimler.png)

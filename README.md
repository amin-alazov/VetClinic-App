# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası, Adı Soyadı:** B231210576 - AMIN ALAZOVI
- **Ders Grubu:** 1.A
- **GitHub Bağlantısı:** https://github.com/amin-alazov/VetClinic-App

---

## Proje Hakkında Kısa Açıklama

Bu proje, Sakarya Üniversitesi **Web Programlama (2026-2027 Güz Dönemi)** dersi kapsamında geliştirilen, **ASP.NET Core MVC (.NET 10 LTS)** tabanlı kapsamlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Uygulama; veteriner kliniğinin sunduğu hizmetlerin (süre ve ücret bilgileriyle birlikte), veteriner hekimlerin uzmanlık alanları ile çalışma saatlerinin, hayvan sahiplerine ait evcil hayvan profillerinin, muayene notlarının ve aşı takvimlerinin tek bir merkezden güvenli şekilde yönetilmesini sağlar. Ayrıca sistem, iş mantığını ortak bir servis katmanı üzerinden hem **REST API** uçları hem de yapay zekâ asistanlarının doğrudan çağırabileceği bir **MCP (Model Context Protocol)** sunucusu aracılığıyla dış dünyaya sunar.

## Planlanan Temel Modüller

1. **Klinik ve Hizmet Yönetimi:** Klinik çalışma saatleri ile sunulan veterinerlik hizmetlerinin (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım vb.) süre ve ücret bazlı tanımlanması.
2. **Veteriner Hekim Yönetimi:** Hekim profilleri, uzmanlık alanları, verebildikleri hizmetler ve haftalık müsaitlik takvimlerinin yönetimi.
3. **Hayvan Sahibi ve Hasta (Evcil Hayvan) Takibi:** Üyelerin birden fazla evcil hayvan kaydı oluşturması, geçmiş/yaklaşan aşı kayıtlarının tutulması ve tamamlanan randevular için hekim muayene notlarının girilmesi.
4. **Akıllı Randevu ve Onay Sistemi:** Hizmet süresi, hekim müsaitliği ve mevcut randevular dikkate alınarak çakışma kontrolü yapılması; randevuların `Bekliyor` durumunda oluşturulup ilgili hekim veya yönetici tarafından onaylanması/reddedilmesi.
5. **Raporlama ve REST API:** DTO yapısı ve LINQ sorguları kullanılarak uygun hekim/saat filtreleme, aşı takvimi sorgulama ve hizmet bazlı randevu/ciro raporlama servisleri.
6. **Yapay Zekâ Entegrasyonu (MCP Sunucusu):** `ModelContextProtocol.AspNetCore` kullanılarak yetkilendirme korumalı MCP araçlarının (`uygun_saatler`, `asi_takvimi`, `randevu_olustur` vb.) sunulması.

## Kullanılacak Teknolojiler

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** Entity Framework Core (Code First, Migrations), LINQ, SQLite / SQL Server / PostgreSQL
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Rol bazlı yetkilendirme: `Admin`, `Veteriner`, `Üye`)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- **Frontend:** HTML5, CSS3, Bootstrap 5, JavaScript, jQuery

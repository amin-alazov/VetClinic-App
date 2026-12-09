using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using VetClinicApp.Constants;
using VetClinicApp.Models.Appointments;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.McpTools;

[McpServerToolType]
[Authorize]
public sealed class VetClinicMcpTools(
    IServiceCatalogService serviceCatalogService,
    IPetService petService,
    IVaccinationService vaccinationService,
    IAppointmentService appointmentService)
{
    [McpServerTool(Name = "hizmetleri_listele", Title = "Klinik Hizmetlerini Listele", ReadOnly = true, Idempotent = true)]
    [Description("Veteriner kliniğinde sunulan tüm aktif hizmetleri, ID numaralarını, sürelerini (dakika) ve ücretlerini (TL) listeler.")]
    public async Task<object> ListActiveServicesAsync(CancellationToken ct)
    {
        var services = await serviceCatalogService.GetActiveServicesAsync(ct);

        return new
        {
            toplamHizmet = services.Count,
            hizmetler = services.Select(s => new
            {
                hizmetId = s.Id,
                ad = s.Name,
                aciklama = s.Description,
                sureDakika = s.DurationMinutes,
                ucretTL = s.Price
            })
        };
    }

    [McpServerTool(Name = "hayvanlarimi_listele", Title = "Evcil Hayvanlarımı Listele", ReadOnly = true, Idempotent = true)]
    [Description("Oturum açmış hayvan sahibinin sistemde kayıtlı kendi evcil hayvanlarını ve ID numaralarını listeler.")]
    public async Task<object> ListMyPetsAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        var userId = GetRequiredUserId(user);
        var pets = await petService.GetOwnedPetsAsync(userId, ct);

        return new
        {
            toplamEvcilHayvan = pets.Count,
            evcilHayvanlar = pets.Select(p => new
            {
                evcilHayvanId = p.Id,
                ad = p.Name,
                tur = p.Species,
                irk = p.Breed,
                cinsiyet = p.Gender,
                agirlikKg = p.WeightKg,
                dogumTarihi = p.BirthDate?.ToString("yyyy-MM-dd")
            })
        };
    }

    [McpServerTool(Name = "uygun_saatler", Title = "Müsait Hekim ve Saatleri Sorgula", ReadOnly = true, Idempotent = true)]
    [Description("Belirtilen hizmet ID ve tarih (YYYY-MM-DD) için hizmeti verebilen veteriner hekimleri ve hizmet süresine göre çakışmasız boş randevu saatlerini döner.")]
    public async Task<object> GetAvailableSlotsAsync(
        [Description("Klinik hizmet ID numarası (hizmetleri_listele aracından öğrenilebilir)")] int hizmetId,
        [Description("Sorgulanacak randevu tarihi (YYYY-MM-DD formatında, örn: 2026-12-16)")] string tarih,
        CancellationToken ct)
    {
        if (!DateOnly.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return new
            {
                basarili = false,
                hata = "Tarih formatı geçersiz. Lütfen YYYY-MM-DD formatında giriniz (örn: 2026-12-16)."
            };
        }

        var result = await appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate, ct: ct);
        if (!result.IsSuccess)
        {
            return new
            {
                basarili = false,
                hata = result.ErrorMessage
            };
        }

        var data = result.Data!;
        return new
        {
            basarili = true,
            hizmetId = data.ServiceId,
            hizmetAdi = data.ServiceName,
            sureDakika = data.DurationMinutes,
            ucretTL = data.Price,
            tarih = data.Date.ToString("yyyy-MM-dd"),
            gun = data.Date.DayOfWeek.ToTurkishName(),
            hekimler = data.Veterinarians.Select(v => new
            {
                hekimId = v.VeterinarianId,
                hekimAdi = v.FullName,
                unvan = v.Title,
                uzmanliklar = v.Specialties,
                gorevdeMi = v.IsWorkingOnDate,
                calismaSaatleri = v.WorkingHoursText,
                bosRandevuSaatleri = v.AvailableSlots.Select(s => s.StartTimeText).ToList()
            })
        };
    }

    [McpServerTool(Name = "asi_takvimi", Title = "Evcil Hayvan Aşı Takvimi", ReadOnly = true, Idempotent = true)]
    [Description("Giriş yapmış hayvan sahibinin belirtilen isimdeki evcil hayvanına (örn: Pamuk) ait geçmiş aşı kayıtlarını ve yaklaşan bir sonraki aşı tarihini döner.")]
    public async Task<object> GetPetVaccinationScheduleAsync(
        ClaimsPrincipal user,
        [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId(user);
        var result = await vaccinationService.GetScheduleByPetNameAsync(userId, hayvanAdi, ct);

        if (!result.IsSuccess)
        {
            return new
            {
                basarili = false,
                hata = result.ErrorMessage
            };
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var records = result.Data!;

        var nextUpcoming = records
            .Where(r => r.NextDoseDate.HasValue && r.NextDoseDate.Value >= today)
            .OrderBy(r => r.NextDoseDate)
            .FirstOrDefault();

        return new
        {
            basarili = true,
            hayvanAdi = hayvanAdi.Trim(),
            toplamAsiKaydi = records.Count,
            siradakiEnYakinAsi = nextUpcoming is null
                ? null
                : new
                {
                    asiAdi = nextUpcoming.VaccineName,
                    sonrakiDozTarihi = nextUpcoming.NextDoseDate!.Value.ToString("yyyy-MM-dd"),
                    kalanGun = nextUpcoming.NextDoseDate.Value.DayNumber - today.DayNumber
                },
            tumAsiKayitlari = records.Select(r => new
            {
                asiId = r.Id,
                asiAdi = r.VaccineName,
                yapildigiTarih = r.AdministeredDate.ToString("yyyy-MM-dd"),
                sonrakiDozTarihi = r.NextDoseDate?.ToString("yyyy-MM-dd"),
                kalanGun = r.NextDoseDate.HasValue ? (int?)(r.NextDoseDate.Value.DayNumber - today.DayNumber) : null,
                uygulayanHekim = r.Veterinarian?.FullName ?? "Klinik Kaydı",
                notlar = r.Notes
            })
        };
    }

    [McpServerTool(Name = "randevu_olustur", Title = "Yeni Randevu Oluştur", ReadOnly = false, Destructive = false)]
    [Description("Oturum açmış kullanıcının kendi evcil hayvanı için seçilen hizmet, veteriner hekim ve başlangıç zamanına göre 'Bekliyor' durumunda yeni bir randevu oluşturur. Çakışma veya mesai dışı durum varsa nedenini açıklar.")]
    public async Task<object> CreateAppointmentAsync(
        ClaimsPrincipal user,
        [Description("Evcil hayvan ID numarası (hayvanlarimi_listele aracından öğrenilebilir)")] int evcilHayvanId,
        [Description("Klinik hizmet ID numarası")] int hizmetId,
        [Description("Veteriner hekim ID numarası")] int veterinerHekimId,
        [Description("Randevu başlangıç tarih ve saati (ISO 8601: YYYY-MM-DDTHH:mm, örn: 2026-12-16T10:30)")] string baslangicZamani,
        [Description("Opsiyonel şikayet veya randevu notu")] string? sikayetNotu = null,
        CancellationToken ct = default)
    {
        var userId = GetRequiredUserId(user);
        var isAdmin = user.IsInRole(AppRoles.Admin);

        if (!DateTime.TryParse(baslangicZamani.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedStart))
        {
            return new
            {
                basarili = false,
                hata = "Başlangıç zamanı formatı geçersiz. Lütfen YYYY-MM-DDTHH:mm formatında giriniz (örn: 2026-12-16T10:30)."
            };
        }

        var bookingModel = new AppointmentBookingViewModel
        {
            PetId = evcilHayvanId,
            ServiceId = hizmetId,
            VeterinarianId = veterinerHekimId,
            AppointmentDate = DateOnly.FromDateTime(parsedStart),
            StartTime = TimeOnly.FromDateTime(parsedStart),
            OwnerNotes = string.IsNullOrWhiteSpace(sikayetNotu) ? "MCP Yapay Zekâ Asistanı üzerinden oluşturuldu." : sikayetNotu.Trim()
        };

        // MVC ve REST API ile birebir AYNI servis katmanı metodu çağrılır
        var createResult = await appointmentService.CreateAsync(bookingModel, userId, isAdmin, ct);
        if (!createResult.IsSuccess)
        {
            return new
            {
                basarili = false,
                hata = createResult.ErrorMessage
            };
        }

        var details = await appointmentService.GetDetailsAsync(createResult.Data, userId, isAdmin, isVeteriner: false, ct);
        var appt = details.Data!;

        return new
        {
            basarili = true,
            mesaj = "Randevu talebi başarıyla 'Bekliyor' durumunda oluşturuldu.",
            randevu = new
            {
                randevuId = appt.Id,
                evcilHayvan = appt.Pet.Name,
                hizmet = appt.Service.Name,
                hekim = appt.Veterinarian.FullName,
                baslangic = appt.StartDateTime.ToString("yyyy-MM-dd HH:mm"),
                bitis = appt.EndDateTime.ToString("yyyy-MM-dd HH:mm"),
                sureDakika = appt.DurationMinutes,
                ucretTL = appt.Price,
                durum = appt.Status.ToString()
            }
        };
    }

    private static string GetRequiredUserId(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("Kullanıcı kimliği doğrulanamadı. Geçerli bir JWT Bearer token gereklidir.");
}

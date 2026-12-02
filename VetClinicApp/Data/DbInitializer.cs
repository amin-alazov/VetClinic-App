using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Constants;
using VetClinicApp.Entities;
using VetClinicApp.Entities.Enums;

namespace VetClinicApp.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var context = provider.GetRequiredService<ApplicationDbContext>();
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        // 1. Rolleri oluştur
        string[] roles = [AppRoles.Admin, AppRoles.Veteriner, AppRoles.Uye];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                EnsureIdentitySuccess(roleResult, $"Rol oluşturulamadı: {role}");
            }
        }

        // 2. Zorunlu Yönetici (Admin) hesabını oluştur: b231210576@sakarya.edu.tr / sau
        await EnsureUserInRoleAsync(
            userManager,
            email: "b231210576@sakarya.edu.tr",
            password: "sau",
            fullName: "Amin Alazovi",
            phone: "+90 555 100 00 01",
            role: AppRoles.Admin);

        // 3. Klinik ayarlarını oluştur
        if (!await context.ClinicSettings.AnyAsync())
        {
            context.ClinicSettings.Add(new ClinicSettings
            {
                Name = "PatiVet Sakarya Veteriner Kliniği",
                Address = "Kemalpaşa Mah. Üniversite Cad. Esentepe Kampüsü Yanı, Serdivan / Sakarya",
                Phone = "+90 (264) 295 50 00",
                Email = "iletisim@pativetsakarya.com",
                Description = "Modern teşhis ekipmanları, uzman veteriner hekim kadrosu ve koruyucu hekimlik yaklaşımıyla can dostlarınızın sağlığı için hizmetinizdeyiz.",
                OpeningTime = new TimeOnly(9, 0),
                ClosingTime = new TimeOnly(18, 0),
                SlotIntervalMinutes = 30
            });
            await context.SaveChangesAsync();
        }

        // 4. Uzmanlık alanlarını oluştur
        if (!await context.Specialties.AnyAsync())
        {
            context.Specialties.AddRange(
                new Specialty { Name = "Küçük Hayvan Hekimliği", Description = "Kedi ve köpek iç hastalıkları, koruyucu hekimlik ve aşı takibi." },
                new Specialty { Name = "Veteriner Cerrahi", Description = "Yumuşak doku cerrahisi, kısırlaştırma ve ortopedik operasyonlar." },
                new Specialty { Name = "Diş ve Ağız Sağlığı", Description = "Ultrasonik diş taşı temizliği, periodontal tedavi ve ağız bakımı." },
                new Specialty { Name = "Dermatoloji ve Bakım", Description = "Deri hastalıkları, alerji yönetimi, medikal banyo ve tıraş." },
                new Specialty { Name = "Egzotik Hayvanlar", Description = "Kuş, kemirgen ve egzotik evcil hayvan muayenesi." }
            );
            await context.SaveChangesAsync();
        }

        // 5. Hizmetleri (farklı süre ve ücretlerle) oluştur
        if (!await context.Services.AnyAsync())
        {
            context.Services.AddRange(
                new Service
                {
                    Name = "Genel Muayene",
                    Description = "Kapsamlı fiziksel muayene, ateş, kalp-akciğer oskültasyonu ve genel sağlık değerlendirmesi.",
                    DurationMinutes = 30,
                    Price = 650.00m,
                    IsActive = true
                },
                new Service
                {
                    Name = "Aşı Uygulaması ve Kontrol",
                    Description = "Karma, kuduz, lösemi veya bronşin aşısı uygulaması ve aşı öncesi genel kontrol.",
                    DurationMinutes = 30,
                    Price = 550.00m,
                    IsActive = true
                },
                new Service
                {
                    Name = "Diş Taşı Temizliği",
                    Description = "Sedasyon altında ultrasonik diş taşı temizliği (detartraj) ve ağız içi hijyen bakımı.",
                    DurationMinutes = 60,
                    Price = 1850.00m,
                    IsActive = true
                },
                new Service
                {
                    Name = "Kısırlaştırma Operasyonu",
                    Description = "Steril ameliyathane koşullarında genel anestezi altında kısırlaştırma ve post-operatif kontrol.",
                    DurationMinutes = 120,
                    Price = 4200.00m,
                    IsActive = true
                },
                new Service
                {
                    Name = "Tıraş ve Medikal Bakım",
                    Description = "Tüy sağlığına uygun makas/makine tıraşı, tırnak kesimi, kulak temizliği ve medikal bakım.",
                    DurationMinutes = 45,
                    Price = 900.00m,
                    IsActive = true
                },
                new Service
                {
                    Name = "Egzotik Hayvan Muayenesi",
                    Description = "Kafes kuşları, tavşan, hamster ve diğer egzotik dostlar için özel klinik muayene.",
                    DurationMinutes = 45,
                    Price = 750.00m,
                    IsActive = true
                }
            );
            await context.SaveChangesAsync();
        }

        // 6. Demo Veteriner Hekimleri, uzmanlıklarını, verdikleri hizmetleri ve çalışma saatlerini oluştur
        if (!await context.Veterinarians.AnyAsync())
        {
            var specialties = await context.Specialties.ToDictionaryAsync(s => s.Name);
            var servicesList = await context.Services.ToDictionaryAsync(s => s.Name);

            var vet1User = await EnsureUserInRoleAsync(
                userManager,
                email: "dr.ahmet@sakarya.edu.tr",
                password: "sau123",
                fullName: "Uzm. Vet. Hekim Ahmet Yılmaz",
                phone: "+90 555 200 10 01",
                role: AppRoles.Veteriner);

            var vet2User = await EnsureUserInRoleAsync(
                userManager,
                email: "dr.zeynep@sakarya.edu.tr",
                password: "sau123",
                fullName: "Vet. Hekim Zeynep Kaya",
                phone: "+90 555 200 10 02",
                role: AppRoles.Veteriner);

            var vet3User = await EnsureUserInRoleAsync(
                userManager,
                email: "dr.emre@sakarya.edu.tr",
                password: "sau123",
                fullName: "Vet. Hekim Emre Demir",
                phone: "+90 555 200 10 03",
                role: AppRoles.Veteriner);

            var vet1 = new Veterinarian
            {
                UserId = vet1User.Id,
                FullName = "Uzm. Vet. Hekim Ahmet Yılmaz",
                Title = "Cerrahi ve İç Hastalıkları Uzmanı",
                Biography = "10 yılı aşkın klinik ve yumuşak doku cerrahisi deneyimine sahiptir. Küçük hayvan iç hastalıkları ve steril operasyon süreçlerini yönetmektedir.",
                Phone = "+90 555 200 10 01",
                IsActive = true,
                VeterinarianSpecialties =
                [
                    new VeterinarianSpecialty { SpecialtyId = specialties["Küçük Hayvan Hekimliği"].Id },
                    new VeterinarianSpecialty { SpecialtyId = specialties["Veteriner Cerrahi"].Id }
                ],
                VeterinarianServices =
                [
                    new VeterinarianService { ServiceId = servicesList["Genel Muayene"].Id },
                    new VeterinarianService { ServiceId = servicesList["Aşı Uygulaması ve Kontrol"].Id },
                    new VeterinarianService { ServiceId = servicesList["Kısırlaştırma Operasyonu"].Id }
                ],
                Availabilities = BuildWeeklySchedule(
                    workDays: [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday],
                    start: new TimeOnly(9, 0),
                    end: new TimeOnly(17, 0))
            };

            var vet2 = new Veterinarian
            {
                UserId = vet2User.Id,
                FullName = "Vet. Hekim Zeynep Kaya",
                Title = "Diş Sağlığı ve Dermatoloji Hekimi",
                Biography = "Kedi ve köpeklerde periodontal diş tedavileri, alerjik deri hastalıkları ve koruyucu aşı programları üzerine uzmanlaşmıştır.",
                Phone = "+90 555 200 10 02",
                IsActive = true,
                VeterinarianSpecialties =
                [
                    new VeterinarianSpecialty { SpecialtyId = specialties["Küçük Hayvan Hekimliği"].Id },
                    new VeterinarianSpecialty { SpecialtyId = specialties["Diş ve Ağız Sağlığı"].Id },
                    new VeterinarianSpecialty { SpecialtyId = specialties["Dermatoloji ve Bakım"].Id }
                ],
                VeterinarianServices =
                [
                    new VeterinarianService { ServiceId = servicesList["Genel Muayene"].Id },
                    new VeterinarianService { ServiceId = servicesList["Aşı Uygulaması ve Kontrol"].Id },
                    new VeterinarianService { ServiceId = servicesList["Diş Taşı Temizliği"].Id },
                    new VeterinarianService { ServiceId = servicesList["Tıraş ve Medikal Bakım"].Id }
                ],
                Availabilities = BuildWeeklySchedule(
                    workDays: [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday],
                    start: new TimeOnly(9, 0),
                    end: new TimeOnly(18, 0))
            };

            var vet3 = new Veterinarian
            {
                UserId = vet3User.Id,
                FullName = "Vet. Hekim Emre Demir",
                Title = "Egzotik ve Küçük Hayvan Hekimi",
                Biography = "Kafes kuşları, kemirgenler ve egzotik türlerin klinik muayene ve beslenme danışmanlığı alanında çalışmaktadır.",
                Phone = "+90 555 200 10 03",
                IsActive = true,
                VeterinarianSpecialties =
                [
                    new VeterinarianSpecialty { SpecialtyId = specialties["Egzotik Hayvanlar"].Id },
                    new VeterinarianSpecialty { SpecialtyId = specialties["Küçük Hayvan Hekimliği"].Id }
                ],
                VeterinarianServices =
                [
                    new VeterinarianService { ServiceId = servicesList["Genel Muayene"].Id },
                    new VeterinarianService { ServiceId = servicesList["Aşı Uygulaması ve Kontrol"].Id },
                    new VeterinarianService { ServiceId = servicesList["Egzotik Hayvan Muayenesi"].Id }
                ],
                Availabilities = BuildWeeklySchedule(
                    workDays: [DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday],
                    start: new TimeOnly(10, 0),
                    end: new TimeOnly(18, 0))
            };

            context.Veterinarians.AddRange(vet1, vet2, vet3);
            await context.SaveChangesAsync();
        }

        // 7. Demo Hayvan Sahipleri (Üye), Evcil Hayvanlar (Pamuk dahil), Aşı Kayıtları ve Örnek Randevular
        if (!await context.Pets.AnyAsync())
        {
            var owner1 = await EnsureUserInRoleAsync(
                userManager,
                email: "uye@sakarya.edu.tr",
                password: "sau123",
                fullName: "Elif Arslan",
                phone: "+90 555 300 20 01",
                role: AppRoles.Uye);

            var owner2 = await EnsureUserInRoleAsync(
                userManager,
                email: "uye2@sakarya.edu.tr",
                password: "sau123",
                fullName: "Murat Çelik",
                phone: "+90 555 300 20 02",
                role: AppRoles.Uye);

            var vets = await context.Veterinarians.OrderBy(v => v.Id).ToListAsync();
            var servicesList = await context.Services.ToDictionaryAsync(s => s.Name);

            var pamuk = new Pet
            {
                OwnerId = owner1.Id,
                Name = "Pamuk",
                Species = "Kedi",
                Breed = "British Shorthair",
                Gender = "Dişi",
                BirthDate = new DateOnly(2024, 3, 15),
                WeightKg = 4.20m,
                MicrochipNumber = "TR-54000100234",
                Notes = "Tavuk proteinine karşı hafif hassasiyeti var, klinik ortamında sakin."
            };

            var tarcin = new Pet
            {
                OwnerId = owner1.Id,
                Name = "Tarçın",
                Species = "Köpek",
                Breed = "Golden Retriever",
                Gender = "Erkek",
                BirthDate = new DateOnly(2023, 7, 20),
                WeightKg = 28.50m,
                MicrochipNumber = "TR-54000100589",
                Notes = "Düzenli dış parazit ve eklem destek takibi yapılıyor."
            };

            var boncuk = new Pet
            {
                OwnerId = owner2.Id,
                Name = "Boncuk",
                Species = "Kuş",
                Breed = "Muhabbet Kuşu",
                Gender = "Erkek",
                BirthDate = new DateOnly(2025, 5, 10),
                WeightKg = 0.04m,
                Notes = "Mevsim geçişlerinde vitamin desteği alıyor."
            };

            context.Pets.AddRange(pamuk, tarcin, boncuk);
            await context.SaveChangesAsync();

            var today = DateOnly.FromDateTime(DateTime.Today);

            context.VaccinationRecords.AddRange(
                new VaccinationRecord
                {
                    PetId = pamuk.Id,
                    VeterinarianId = vets[1].Id,
                    VaccineName = "Karma Aşı (FVRCP)",
                    AdministeredDate = today.AddMonths(-6),
                    NextDoseDate = today.AddDays(18),
                    Notes = "Aşı sonrası reaksiyon gözlenmedi. Rapel dozu yaklaşıyor."
                },
                new VaccinationRecord
                {
                    PetId = pamuk.Id,
                    VeterinarianId = vets[0].Id,
                    VaccineName = "Kuduz Aşısı",
                    AdministeredDate = today.AddMonths(-3),
                    NextDoseDate = today.AddMonths(9),
                    Notes = "Yıllık koruyucu kuduz aşısı uygulandı."
                },
                new VaccinationRecord
                {
                    PetId = tarcin.Id,
                    VeterinarianId = vets[0].Id,
                    VaccineName = "Bronşin (Kennel Cough)",
                    AdministeredDate = today.AddMonths(-4),
                    NextDoseDate = today.AddMonths(2),
                    Notes = "6 aylık koruyucu doz tamamlandı."
                }
            );

            var pastDay = GetClosestPastWeekday(DateTime.Today.AddDays(-10), DayOfWeek.Wednesday);
            var upcomingWed = GetNextWeekday(DateTime.Today.AddDays(2), DayOfWeek.Wednesday);
            var upcomingThu = GetNextWeekday(DateTime.Today.AddDays(3), DayOfWeek.Thursday);

            var examService = servicesList["Genel Muayene"];
            var dentalService = servicesList["Diş Taşı Temizliği"];

            var completedStart = DateTime.SpecifyKind(pastDay.AddHours(10).AddMinutes(30), DateTimeKind.Unspecified);
            var approvedStart = DateTime.SpecifyKind(upcomingWed.AddHours(11), DateTimeKind.Unspecified);
            var pendingStart = DateTime.SpecifyKind(upcomingThu.AddHours(14), DateTimeKind.Unspecified);

            context.Appointments.AddRange(
                new Appointment
                {
                    PetId = pamuk.Id,
                    VeterinarianId = vets[0].Id,
                    ServiceId = examService.Id,
                    StartDateTime = completedStart,
                    EndDateTime = completedStart.AddMinutes(examService.DurationMinutes),
                    DurationMinutes = examService.DurationMinutes,
                    Price = examService.Price,
                    Status = AppointmentStatus.Tamamlandi,
                    OwnerNotes = "Yıllık rutin kontrol ve kilo takibi.",
                    ExaminationNote = "Genel sağlık durumu çok iyi. Ağırlık 4.20 kg, vücut kondisyon skoru ideal. Hafif diş taşı başlangıcı gözlemlendi, diş temizliği önerildi."
                },
                new Appointment
                {
                    PetId = pamuk.Id,
                    VeterinarianId = vets[1].Id,
                    ServiceId = dentalService.Id,
                    StartDateTime = approvedStart,
                    EndDateTime = approvedStart.AddMinutes(dentalService.DurationMinutes),
                    DurationMinutes = dentalService.DurationMinutes,
                    Price = dentalService.Price,
                    Status = AppointmentStatus.Onaylandi,
                    OwnerNotes = "Önceki muayenede önerilen diş taşı temizliği için randevu."
                },
                new Appointment
                {
                    PetId = tarcin.Id,
                    VeterinarianId = vets[0].Id,
                    ServiceId = examService.Id,
                    StartDateTime = pendingStart,
                    EndDateTime = pendingStart.AddMinutes(examService.DurationMinutes),
                    DurationMinutes = examService.DurationMinutes,
                    Price = examService.Price,
                    Status = AppointmentStatus.Bekliyor,
                    OwnerNotes = "Sağ arka patide hafif aksama kontrolü."
                }
            );

            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserInRoleAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string phone,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                PhoneNumber = phone,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            EnsureIdentitySuccess(createResult, $"Kullanıcı oluşturulamadı ({email})");
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var addRoleResult = await userManager.AddToRoleAsync(user, role);
            EnsureIdentitySuccess(addRoleResult, $"Kullanıcıya rol atanamadı ({email} -> {role})");
        }

        return user;
    }

    private static List<VeterinarianAvailability> BuildWeeklySchedule(
        DayOfWeek[] workDays,
        TimeOnly start,
        TimeOnly end)
    {
        var list = new List<VeterinarianAvailability>();
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            var isWorking = workDays.Contains(day);
            list.Add(new VeterinarianAvailability
            {
                DayOfWeek = day,
                StartTime = start,
                EndTime = end,
                IsWorkingDay = isWorking
            });
        }

        return list;
    }

    private static DateTime GetNextWeekday(DateTime fromDate, DayOfWeek targetDay)
    {
        var date = fromDate.Date;
        while (date.DayOfWeek != targetDay)
        {
            date = date.AddDays(1);
        }

        return date;
    }

    private static DateTime GetClosestPastWeekday(DateTime fromDate, DayOfWeek targetDay)
    {
        var date = fromDate.Date;
        while (date.DayOfWeek != targetDay)
        {
            date = date.AddDays(-1);
        }

        return date;
    }

    private static void EnsureIdentitySuccess(IdentityResult result, string contextMessage)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"{contextMessage}: {errors}");
        }
    }
}

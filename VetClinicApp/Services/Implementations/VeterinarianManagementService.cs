using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Constants;
using VetClinicApp.Data;
using VetClinicApp.Entities;
using VetClinicApp.Models.Veterinarians;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Services.Implementations;

public sealed class VeterinarianManagementService(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    IClinicSettingsService clinicSettingsService,
    IWebHostEnvironment environment) : IVeterinarianService
{
    private static readonly HashSet<string> AllowedImageExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private const long MaxPhotoSizeBytes = 2 * 1024 * 1024;

    public async Task<IReadOnlyList<Veterinarian>> GetActiveShowcaseAsync(CancellationToken ct = default)
    {
        return await context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive)
            .Include(v => v.VeterinarianSpecialties)
                .ThenInclude(vs => vs.Specialty)
            .OrderBy(v => v.FullName)
            .ToListAsync(ct);
    }

    public async Task<VeterinarianCatalogViewModel> GetCatalogAsync(
        int? specialtyId,
        int? serviceId,
        bool includeInactive,
        CancellationToken ct = default)
    {
        var query = context.Veterinarians.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(v => v.IsActive);
        }

        if (specialtyId.HasValue)
        {
            query = query.Where(v => v.VeterinarianSpecialties.Any(vs => vs.SpecialtyId == specialtyId.Value));
        }

        if (serviceId.HasValue)
        {
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId.Value));
        }

        var cards = await query
            .OrderByDescending(v => v.IsActive)
            .ThenBy(v => v.FullName)
            .Select(v => new VeterinarianCardViewModel
            {
                Id = v.Id,
                FullName = v.FullName,
                Title = v.Title,
                Email = v.User.Email ?? string.Empty,
                Phone = v.Phone,
                Biography = v.Biography,
                PhotoUrl = v.PhotoUrl,
                IsActive = v.IsActive,
                Specialties = v.VeterinarianSpecialties
                    .OrderBy(vs => vs.Specialty.Name)
                    .Select(vs => vs.Specialty.Name)
                    .ToList(),
                Services = v.VeterinarianServices
                    .Where(vs => vs.Service.IsActive)
                    .OrderBy(vs => vs.Service.Name)
                    .Select(vs => vs.Service.Name)
                    .ToList(),
                WorkingDaysCount = v.Availabilities.Count(a => a.IsWorkingDay),
                AppointmentCount = v.Appointments.Count
            })
            .ToListAsync(ct);

        var specialties = await context.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SelectionOptionViewModel { Id = s.Id, Label = s.Name })
            .ToListAsync(ct);

        var services = await context.Services
            .AsNoTracking()
            .Where(s => includeInactive || s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new SelectionOptionViewModel
            {
                Id = s.Id,
                Label = s.Name,
                SubLabel = $"{s.DurationMinutes} dk — {s.Price:N2} ₺"
            })
            .ToListAsync(ct);

        return new VeterinarianCatalogViewModel
        {
            SpecialtyId = specialtyId,
            ServiceId = serviceId,
            IncludeInactive = includeInactive,
            Specialties = specialties,
            Services = services,
            Veterinarians = cards
        };
    }

    public async Task<Veterinarian?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default)
    {
        return await context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.VeterinarianSpecialties)
                .ThenInclude(vs => vs.Specialty)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .Include(v => v.Appointments)
            .FirstOrDefaultAsync(v => v.Id == id, ct);
    }

    public async Task<Veterinarian?> GetByUserIdWithDetailsAsync(string userId, CancellationToken ct = default)
    {
        return await context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.VeterinarianSpecialties)
                .ThenInclude(vs => vs.Specialty)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .Include(v => v.Appointments)
            .FirstOrDefaultAsync(v => v.UserId == userId, ct);
    }

    public async Task PopulateFormOptionsAsync(VeterinarianFormBaseViewModel model, CancellationToken ct = default)
    {
        var clinic = await clinicSettingsService.GetSettingsAsync(ct);
        if (clinic is not null)
        {
            model.ClinicOpeningTime = clinic.OpeningTime;
            model.ClinicClosingTime = clinic.ClosingTime;
        }

        model.AvailableSpecialties = await context.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SelectionOptionViewModel
            {
                Id = s.Id,
                Label = s.Name,
                SubLabel = s.Description
            })
            .ToListAsync(ct);

        model.AvailableServices = await context.Services
            .AsNoTracking()
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.Name)
            .Select(s => new SelectionOptionViewModel
            {
                Id = s.Id,
                Label = s.IsActive ? s.Name : $"{s.Name} (Pasif)",
                SubLabel = $"{s.DurationMinutes} dk — {s.Price:N2} ₺"
            })
            .ToListAsync(ct);

        if (model.Schedule.Count != 7)
        {
            model.Schedule = VeterinarianFormBaseViewModel.BuildDefaultSchedule();
        }
        else
        {
            model.Schedule = model.Schedule
                .OrderBy(s => s.DayOfWeek.ToMondayFirstOrder())
                .ToList();
        }
    }

    public async Task<VeterinarianEditViewModel?> GetEditFormAsync(int id, CancellationToken ct = default)
    {
        var vet = await context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.VeterinarianSpecialties)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

        if (vet is null)
        {
            return null;
        }

        var existingScheduleByDay = vet.Availabilities.ToDictionary(a => a.DayOfWeek);
        var schedule = DayOfWeekExtensions.OrderedWeekDays
            .Select(day =>
            {
                if (existingScheduleByDay.TryGetValue(day, out var avail))
                {
                    return new ScheduleDayInputModel
                    {
                        DayOfWeek = day,
                        IsWorkingDay = avail.IsWorkingDay,
                        StartTime = avail.StartTime,
                        EndTime = avail.EndTime
                    };
                }

                return new ScheduleDayInputModel
                {
                    DayOfWeek = day,
                    IsWorkingDay = false,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0)
                };
            })
            .ToList();

        var model = new VeterinarianEditViewModel
        {
            Id = vet.Id,
            FullName = vet.FullName,
            Title = vet.Title,
            Email = vet.User.Email ?? string.Empty,
            Phone = vet.Phone,
            Biography = vet.Biography,
            ExistingPhotoUrl = vet.PhotoUrl,
            IsActive = vet.IsActive,
            SelectedSpecialtyIds = vet.VeterinarianSpecialties.Select(vs => vs.SpecialtyId).ToList(),
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ServiceId).ToList(),
            Schedule = schedule
        };

        await PopulateFormOptionsAsync(model, ct);
        return model;
    }

    public async Task<ServiceResult<int>> CreateAsync(VeterinarianCreateViewModel model, CancellationToken ct = default)
    {
        var validationError = await ValidateBusinessRulesAsync(model, ct);
        if (validationError is not null)
        {
            return ServiceResult<int>.Fail(validationError);
        }

        var email = model.Email.Trim();
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            return ServiceResult<int>.Fail("Bu e-posta adresiyle kayıtlı başka bir kullanıcı hesabı zaten mevcuttur.");
        }

        string? uploadedPhotoUrl = null;
        if (model.PhotoFile is not null)
        {
            var photoResult = await SavePhotoAsync(model.PhotoFile, ct);
            if (!photoResult.IsSuccess)
            {
                return ServiceResult<int>.Fail(photoResult.ErrorMessage!);
            }

            uploadedPhotoUrl = photoResult.Data;
        }

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = model.FullName.Trim(),
                PhoneNumber = model.Phone?.Trim(),
                EmailConfirmed = true
            };

            var createUserResult = await userManager.CreateAsync(user, model.Password);
            if (!createUserResult.Succeeded)
            {
                DeletePhysicalPhotoIfLocal(uploadedPhotoUrl);
                var errors = string.Join(" ", createUserResult.Errors.Select(e => e.Description));
                return ServiceResult<int>.Fail($"Hekim kullanıcı hesabı oluşturulamadı: {errors}");
            }

            var roleResult = await userManager.AddToRoleAsync(user, AppRoles.Veteriner);
            if (!roleResult.Succeeded)
            {
                DeletePhysicalPhotoIfLocal(uploadedPhotoUrl);
                var errors = string.Join(" ", roleResult.Errors.Select(e => e.Description));
                return ServiceResult<int>.Fail($"Hekim rolü atanamadı: {errors}");
            }

            var vet = new Veterinarian
            {
                UserId = user.Id,
                FullName = model.FullName.Trim(),
                Title = string.IsNullOrWhiteSpace(model.Title) ? "Veteriner Hekim" : model.Title.Trim(),
                Phone = model.Phone?.Trim(),
                Biography = model.Biography?.Trim(),
                PhotoUrl = uploadedPhotoUrl,
                IsActive = model.IsActive,
                VeterinarianSpecialties = model.SelectedSpecialtyIds
                    .Distinct()
                    .Select(id => new VeterinarianSpecialty { SpecialtyId = id })
                    .ToList(),
                VeterinarianServices = model.SelectedServiceIds
                    .Distinct()
                    .Select(id => new VeterinarianService { ServiceId = id })
                    .ToList(),
                Availabilities = NormalizeSchedule(model.Schedule)
                    .Select(s => new VeterinarianAvailability
                    {
                        DayOfWeek = s.DayOfWeek,
                        IsWorkingDay = s.IsWorkingDay,
                        StartTime = s.StartTime,
                        EndTime = s.EndTime
                    })
                    .ToList()
            };

            context.Veterinarians.Add(vet);
            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return ServiceResult<int>.Ok(vet.Id);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            DeletePhysicalPhotoIfLocal(uploadedPhotoUrl);
            throw;
        }
    }

    public async Task<ServiceResult> UpdateAsync(int id, VeterinarianEditViewModel model, CancellationToken ct = default)
    {
        var vet = await context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianSpecialties)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

        if (vet is null)
        {
            return ServiceResult.Fail("Güncellenmek istenen veteriner hekim bulunamadı.");
        }

        var validationError = await ValidateBusinessRulesAsync(model, ct);
        if (validationError is not null)
        {
            return ServiceResult.Fail(validationError);
        }

        var email = model.Email.Trim();
        var duplicateEmailUser = await userManager.FindByEmailAsync(email);
        if (duplicateEmailUser is not null && duplicateEmailUser.Id != vet.UserId)
        {
            return ServiceResult.Fail("Bu e-posta adresi başka bir kullanıcı tarafından kullanılmaktadır.");
        }

        string? newPhotoUrl = null;
        if (model.PhotoFile is not null)
        {
            var photoResult = await SavePhotoAsync(model.PhotoFile, ct);
            if (!photoResult.IsSuccess)
            {
                return ServiceResult.Fail(photoResult.ErrorMessage!);
            }

            newPhotoUrl = photoResult.Data;
        }

        var oldPhotoUrl = vet.PhotoUrl;

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            vet.User.FullName = model.FullName.Trim();
            vet.User.Email = email;
            vet.User.UserName = email;
            vet.User.PhoneNumber = model.Phone?.Trim();

            var updateUserResult = await userManager.UpdateAsync(vet.User);
            if (!updateUserResult.Succeeded)
            {
                DeletePhysicalPhotoIfLocal(newPhotoUrl);
                var errors = string.Join(" ", updateUserResult.Errors.Select(e => e.Description));
                return ServiceResult.Fail($"Kullanıcı bilgileri güncellenemedi: {errors}");
            }

            if (!string.IsNullOrWhiteSpace(model.NewPassword))
            {
                var resetToken = await userManager.GeneratePasswordResetTokenAsync(vet.User);
                var passResult = await userManager.ResetPasswordAsync(vet.User, resetToken, model.NewPassword);
                if (!passResult.Succeeded)
                {
                    DeletePhysicalPhotoIfLocal(newPhotoUrl);
                    var errors = string.Join(" ", passResult.Errors.Select(e => e.Description));
                    return ServiceResult.Fail($"Şifre güncellenemedi: {errors}");
                }
            }

            vet.FullName = model.FullName.Trim();
            vet.Title = string.IsNullOrWhiteSpace(model.Title) ? "Veteriner Hekim" : model.Title.Trim();
            vet.Phone = model.Phone?.Trim();
            vet.Biography = model.Biography?.Trim();
            vet.IsActive = model.IsActive;

            if (newPhotoUrl is not null)
            {
                vet.PhotoUrl = newPhotoUrl;
            }

            context.VeterinarianSpecialties.RemoveRange(vet.VeterinarianSpecialties);
            vet.VeterinarianSpecialties = model.SelectedSpecialtyIds
                .Distinct()
                .Select(specId => new VeterinarianSpecialty
                {
                    VeterinarianId = vet.Id,
                    SpecialtyId = specId
                })
                .ToList();

            context.VeterinarianServices.RemoveRange(vet.VeterinarianServices);
            vet.VeterinarianServices = model.SelectedServiceIds
                .Distinct()
                .Select(svcId => new VeterinarianService
                {
                    VeterinarianId = vet.Id,
                    ServiceId = svcId
                })
                .ToList();

            var existingByDay = vet.Availabilities.ToDictionary(a => a.DayOfWeek);
            foreach (var dayInput in NormalizeSchedule(model.Schedule))
            {
                if (existingByDay.TryGetValue(dayInput.DayOfWeek, out var avail))
                {
                    avail.IsWorkingDay = dayInput.IsWorkingDay;
                    avail.StartTime = dayInput.StartTime;
                    avail.EndTime = dayInput.EndTime;
                }
                else
                {
                    vet.Availabilities.Add(new VeterinarianAvailability
                    {
                        VeterinarianId = vet.Id,
                        DayOfWeek = dayInput.DayOfWeek,
                        IsWorkingDay = dayInput.IsWorkingDay,
                        StartTime = dayInput.StartTime,
                        EndTime = dayInput.EndTime
                    });
                }
            }

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            if (newPhotoUrl is not null && !string.IsNullOrWhiteSpace(oldPhotoUrl))
            {
                DeletePhysicalPhotoIfLocal(oldPhotoUrl);
            }

            return ServiceResult.Ok();
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            DeletePhysicalPhotoIfLocal(newPhotoUrl);
            throw;
        }
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var vet = await context.Veterinarians
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

        if (vet is null)
        {
            return ServiceResult.Fail("Silinmek istenen veteriner hekim bulunamadı.");
        }

        var hasAppointments = await context.Appointments
            .AnyAsync(a => a.VeterinarianId == id, ct);

        if (hasAppointments)
        {
            return ServiceResult.Fail(
                "Bu veteriner hekime bağlı geçmiş veya aktif randevu kayıtları bulunduğu için silinemez. " +
                "Bunun yerine hekimi düzenleme ekranından 'Pasif' duruma getirebilirsiniz.");
        }

        var photoUrl = vet.PhotoUrl;
        var linkedUser = vet.User;

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        context.Veterinarians.Remove(vet);
        await context.SaveChangesAsync(ct);

        var ownsPets = await context.Pets.AnyAsync(p => p.OwnerId == linkedUser.Id, ct);
        var isAdmin = await userManager.IsInRoleAsync(linkedUser, AppRoles.Admin);
        if (!ownsPets && !isAdmin)
        {
            var deleteUserResult = await userManager.DeleteAsync(linkedUser);
            if (!deleteUserResult.Succeeded)
            {
                await transaction.RollbackAsync(ct);
                return ServiceResult.Fail("Hekimin kullanıcı hesabı silinirken bir hata oluştu.");
            }
        }

        await transaction.CommitAsync(ct);
        DeletePhysicalPhotoIfLocal(photoUrl);

        return ServiceResult.Ok();
    }

    private async Task<string?> ValidateBusinessRulesAsync(VeterinarianFormBaseViewModel model, CancellationToken ct)
    {
        var distinctSpecialties = model.SelectedSpecialtyIds.Distinct().ToList();
        if (distinctSpecialties.Count == 0)
        {
            return "En az bir uzmanlık alanı seçilmelidir.";
        }

        var validSpecialtyCount = await context.Specialties
            .CountAsync(s => distinctSpecialties.Contains(s.Id), ct);
        if (validSpecialtyCount != distinctSpecialties.Count)
        {
            return "Seçilen uzmanlık alanlarından bazıları geçersizdir.";
        }

        var distinctServices = model.SelectedServiceIds.Distinct().ToList();
        if (distinctServices.Count == 0)
        {
            return "Hekimin verebileceği en az bir klinik hizmet seçilmelidir.";
        }

        var validServiceCount = await context.Services
            .CountAsync(s => distinctServices.Contains(s.Id), ct);
        if (validServiceCount != distinctServices.Count)
        {
            return "Seçilen hizmetlerden bazıları geçersizdir.";
        }

        var schedule = NormalizeSchedule(model.Schedule);
        if (!schedule.Any(s => s.IsWorkingDay))
        {
            return "Hekim için haftada en az bir çalışma günü açık olmalıdır.";
        }

        var clinic = await clinicSettingsService.GetSettingsAsync(ct);
        var clinicOpen = clinic?.OpeningTime ?? new TimeOnly(9, 0);
        var clinicClose = clinic?.ClosingTime ?? new TimeOnly(18, 0);

        foreach (var day in schedule.Where(d => d.IsWorkingDay))
        {
            var dayLabel = day.DayOfWeek.ToTurkishName();
            if (day.StartTime >= day.EndTime)
            {
                return $"{dayLabel} günü için başlangıç saati ({day.StartTime:HH:mm}), bitiş saatinden ({day.EndTime:HH:mm}) önce olmalıdır.";
            }

            if (day.StartTime < clinicOpen || day.EndTime > clinicClose)
            {
                return $"{dayLabel} çalışma saatleri ({day.StartTime:HH:mm}–{day.EndTime:HH:mm}), kliniğin genel çalışma saatleri ({clinicOpen:HH:mm}–{clinicClose:HH:mm}) içinde olmalıdır.";
            }
        }

        return null;
    }

    private static List<ScheduleDayInputModel> NormalizeSchedule(List<ScheduleDayInputModel> input)
    {
        var byDay = input
            .GroupBy(x => x.DayOfWeek)
            .ToDictionary(g => g.Key, g => g.First());

        return DayOfWeekExtensions.OrderedWeekDays
            .Select(day => byDay.TryGetValue(day, out var found)
                ? found
                : new ScheduleDayInputModel
                {
                    DayOfWeek = day,
                    IsWorkingDay = false,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0)
                })
            .ToList();
    }

    private async Task<ServiceResult<string>> SavePhotoAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length <= 0)
        {
            return ServiceResult<string>.Fail("Yüklenen fotoğraf dosyası boş olamaz.");
        }

        if (file.Length > MaxPhotoSizeBytes)
        {
            return ServiceResult<string>.Fail("Fotoğraf boyutu en fazla 2 MB olabilir.");
        }

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedImageExtensions.Contains(ext) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<string>.Fail("Yalnızca .jpg, .jpeg, .png veya .webp formatında görsel yükleyebilirsiniz.");
        }

        var uploadsDir = Path.Combine(environment.WebRootPath, "uploads", "vets");
        Directory.CreateDirectory(uploadsDir);

        var safeFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadsDir, safeFileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream, ct);

        return ServiceResult<string>.Ok($"/uploads/vets/{safeFileName}");
    }

    private void DeletePhysicalPhotoIfLocal(string? photoUrl)
    {
        if (string.IsNullOrWhiteSpace(photoUrl) || !photoUrl.StartsWith("/uploads/vets/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(photoUrl);
        var fullPath = Path.Combine(environment.WebRootPath, "uploads", "vets", fileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}

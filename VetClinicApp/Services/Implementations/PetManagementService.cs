using Microsoft.EntityFrameworkCore;
using VetClinicApp.Data;
using VetClinicApp.Entities;
using VetClinicApp.Models.Pets;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Services.Implementations;

public sealed class PetManagementService(
    ApplicationDbContext context,
    IWebHostEnvironment environment) : IPetService
{
    private static readonly HashSet<string> AllowedImageExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private const long MaxPhotoSizeBytes = 2 * 1024 * 1024;

    public async Task<PetIndexViewModel> GetPetsIndexAsync(
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        string? speciesFilter,
        string? searchTerm,
        CancellationToken ct = default)
    {
        var canSeeAll = isAdmin || isVeteriner;
        var baseScope = context.Pets.AsNoTracking();

        if (!canSeeAll)
        {
            // Üye yalnızca kendi evcil hayvanlarını görebilir (Anti-IDOR)
            baseScope = baseScope.Where(p => p.OwnerId == actorUserId);
        }

        var availableSpecies = await baseScope
            .Select(p => p.Species)
            .Distinct()
            .OrderBy(s => s)
            .ToListAsync(ct);

        var filteredQuery = baseScope;

        if (!string.IsNullOrWhiteSpace(speciesFilter))
        {
            var normalizedSpecies = speciesFilter.Trim();
            filteredQuery = filteredQuery.Where(p => p.Species == normalizedSpecies);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            filteredQuery = filteredQuery.Where(p =>
                p.Name.ToLower().Contains(term) ||
                (p.Breed != null && p.Breed.ToLower().Contains(term)) ||
                (p.MicrochipNumber != null && p.MicrochipNumber.ToLower().Contains(term)) ||
                (canSeeAll && (p.Owner.FullName.ToLower().Contains(term) ||
                               (p.Owner.Email != null && p.Owner.Email.ToLower().Contains(term)))));
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        var items = await filteredQuery
            .OrderBy(p => p.Name)
            .Select(p => new PetListItemViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Species = p.Species,
                Breed = p.Breed,
                Gender = p.Gender,
                BirthDate = p.BirthDate,
                WeightKg = p.WeightKg,
                MicrochipNumber = p.MicrochipNumber,
                PhotoUrl = p.PhotoUrl,
                OwnerId = p.OwnerId,
                OwnerFullName = p.Owner.FullName,
                OwnerEmail = p.Owner.Email ?? string.Empty,
                VaccinationCount = p.VaccinationRecords.Count,
                NextVaccineDate = p.VaccinationRecords
                    .Where(vr => vr.NextDoseDate != null && vr.NextDoseDate >= today)
                    .OrderBy(vr => vr.NextDoseDate)
                    .Select(vr => vr.NextDoseDate)
                    .FirstOrDefault(),
                AppointmentCount = p.Appointments.Count
            })
            .ToListAsync(ct);

        return new PetIndexViewModel
        {
            SpeciesFilter = speciesFilter,
            SearchTerm = searchTerm,
            CanManageAll = isAdmin,
            IsReadOnlyStaffView = isVeteriner && !isAdmin,
            AvailableSpecies = availableSpecies,
            Pets = items
        };
    }

    public async Task<IReadOnlyList<Pet>> GetOwnedPetsAsync(string ownerUserId, CancellationToken ct = default)
    {
        return await context.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerUserId)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }

    public async Task<ServiceResult<Pet>> GetDetailsAsync(
        int petId,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        var pet = await context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccinationRecords)
                .ThenInclude(vr => vr.Veterinarian)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Service)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == petId, ct);

        if (pet is null)
        {
            return ServiceResult<Pet>.NotFound("Evcil hayvan kaydı bulunamadı.");
        }

        if (!isAdmin && !isVeteriner && pet.OwnerId != actorUserId)
        {
            return ServiceResult<Pet>.Forbidden("Başka bir hayvan sahibine ait evcil hayvan kaydını görüntüleyemezsiniz.");
        }

        return ServiceResult<Pet>.Ok(pet);
    }

    public async Task PopulateOwnerOptionsAsync(PetFormViewModel model, bool isAdmin, CancellationToken ct = default)
    {
        if (!isAdmin)
        {
            model.AvailableOwners = [];
            return;
        }

        model.AvailableOwners = await context.Users
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .Select(u => new OwnerOptionViewModel
            {
                UserId = u.Id,
                DisplayText = $"{u.FullName} ({u.Email})"
            })
            .ToListAsync(ct);
    }

    public async Task<ServiceResult<PetFormViewModel>> GetEditFormAsync(
        int petId,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var pet = await context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == petId, ct);

        if (pet is null)
        {
            return ServiceResult<PetFormViewModel>.NotFound("Evcil hayvan kaydı bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != actorUserId)
        {
            return ServiceResult<PetFormViewModel>.Forbidden("Başka bir üyeye ait evcil hayvan kaydını düzenleyemezsiniz.");
        }

        var form = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            Gender = pet.Gender,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            MicrochipNumber = pet.MicrochipNumber,
            Notes = pet.Notes,
            ExistingPhotoUrl = pet.PhotoUrl,
            SelectedOwnerId = pet.OwnerId
        };

        await PopulateOwnerOptionsAsync(form, isAdmin, ct);
        return ServiceResult<PetFormViewModel>.Ok(form);
    }

    public async Task<ServiceResult<int>> CreateAsync(
        PetFormViewModel model,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var domainError = ValidatePetRules(model);
        if (domainError is not null)
        {
            return ServiceResult<int>.Fail(domainError);
        }

        // Anti-Overposting: Üye için OwnerId her zaman oturumdaki kullanıcıdan alınır
        var resolvedOwnerId = actorUserId;
        if (isAdmin && !string.IsNullOrWhiteSpace(model.SelectedOwnerId))
        {
            var ownerExists = await context.Users.AnyAsync(u => u.Id == model.SelectedOwnerId, ct);
            if (!ownerExists)
            {
                return ServiceResult<int>.Fail("Seçilen hayvan sahibi hesabı bulunamadı.");
            }

            resolvedOwnerId = model.SelectedOwnerId;
        }

        if (!string.IsNullOrWhiteSpace(model.MicrochipNumber))
        {
            var chip = model.MicrochipNumber.Trim();
            var chipExists = await context.Pets.AnyAsync(p => p.MicrochipNumber == chip, ct);
            if (chipExists)
            {
                return ServiceResult<int>.Fail("Bu mikroçip numarası sistemde başka bir evcil hayvana kayıtlıdır.");
            }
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

        var pet = new Pet
        {
            OwnerId = resolvedOwnerId,
            Name = model.Name.Trim(),
            Species = model.Species.Trim(),
            Breed = model.Breed?.Trim(),
            Gender = model.Gender?.Trim(),
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            MicrochipNumber = string.IsNullOrWhiteSpace(model.MicrochipNumber) ? null : model.MicrochipNumber.Trim(),
            Notes = model.Notes?.Trim(),
            PhotoUrl = uploadedPhotoUrl
        };

        context.Pets.Add(pet);
        await context.SaveChangesAsync(ct);

        return ServiceResult<int>.Ok(pet.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        int petId,
        PetFormViewModel model,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var pet = await context.Pets.FirstOrDefaultAsync(p => p.Id == petId, ct);
        if (pet is null)
        {
            return ServiceResult.NotFound("Güncellenmek istenen evcil hayvan kaydı bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != actorUserId)
        {
            return ServiceResult.Forbidden("Başka bir üyeye ait evcil hayvan kaydını düzenleyemezsiniz.");
        }

        var domainError = ValidatePetRules(model);
        if (domainError is not null)
        {
            return ServiceResult.Fail(domainError);
        }

        if (!string.IsNullOrWhiteSpace(model.MicrochipNumber))
        {
            var chip = model.MicrochipNumber.Trim();
            var chipExists = await context.Pets
                .AnyAsync(p => p.Id != petId && p.MicrochipNumber == chip, ct);
            if (chipExists)
            {
                return ServiceResult.Fail("Bu mikroçip numarası sistemde başka bir evcil hayvana kayıtlıdır.");
            }
        }

        if (isAdmin && !string.IsNullOrWhiteSpace(model.SelectedOwnerId) && model.SelectedOwnerId != pet.OwnerId)
        {
            var ownerExists = await context.Users.AnyAsync(u => u.Id == model.SelectedOwnerId, ct);
            if (!ownerExists)
            {
                return ServiceResult.Fail("Seçilen hayvan sahibi hesabı bulunamadı.");
            }

            pet.OwnerId = model.SelectedOwnerId;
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

        var oldPhotoUrl = pet.PhotoUrl;

        pet.Name = model.Name.Trim();
        pet.Species = model.Species.Trim();
        pet.Breed = model.Breed?.Trim();
        pet.Gender = model.Gender?.Trim();
        pet.BirthDate = model.BirthDate;
        pet.WeightKg = model.WeightKg;
        pet.MicrochipNumber = string.IsNullOrWhiteSpace(model.MicrochipNumber) ? null : model.MicrochipNumber.Trim();
        pet.Notes = model.Notes?.Trim();

        if (newPhotoUrl is not null)
        {
            pet.PhotoUrl = newPhotoUrl;
        }

        await context.SaveChangesAsync(ct);

        if (newPhotoUrl is not null && !string.IsNullOrWhiteSpace(oldPhotoUrl))
        {
            DeletePhysicalPhotoIfLocal(oldPhotoUrl);
        }

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<Pet>> GetForDeleteAsync(
        int petId,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var pet = await context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccinationRecords)
            .Include(p => p.Appointments)
            .FirstOrDefaultAsync(p => p.Id == petId, ct);

        if (pet is null)
        {
            return ServiceResult<Pet>.NotFound("Evcil hayvan kaydı bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != actorUserId)
        {
            return ServiceResult<Pet>.Forbidden("Başka bir üyeye ait evcil hayvan kaydını silemezsiniz.");
        }

        return ServiceResult<Pet>.Ok(pet);
    }

    public async Task<ServiceResult> DeleteAsync(
        int petId,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var pet = await context.Pets.FirstOrDefaultAsync(p => p.Id == petId, ct);
        if (pet is null)
        {
            return ServiceResult.NotFound("Silinmek istenen evcil hayvan kaydı bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != actorUserId)
        {
            return ServiceResult.Forbidden("Başka bir üyeye ait evcil hayvan kaydını silemezsiniz.");
        }

        var hasAppointments = await context.Appointments
            .AnyAsync(a => a.PetId == petId, ct);

        if (hasAppointments)
        {
            return ServiceResult.Fail(
                "Bu evcil hayvana ait geçmiş veya aktif randevu kayıtları bulunduğu için veri bütünlüğü gereği silinemez.");
        }

        var photoUrl = pet.PhotoUrl;
        context.Pets.Remove(pet);
        await context.SaveChangesAsync(ct);

        DeletePhysicalPhotoIfLocal(photoUrl);
        return ServiceResult.Ok();
    }

    private static string? ValidatePetRules(PetFormViewModel model)
    {
        if (model.BirthDate.HasValue && model.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            return "Doğum tarihi bugünden ileri bir tarih olamaz.";
        }

        return null;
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

        var uploadsDir = Path.Combine(environment.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsDir);

        var safeFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadsDir, safeFileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream, ct);

        return ServiceResult<string>.Ok($"/uploads/pets/{safeFileName}");
    }

    private void DeletePhysicalPhotoIfLocal(string? photoUrl)
    {
        if (string.IsNullOrWhiteSpace(photoUrl) || !photoUrl.StartsWith("/uploads/pets/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(photoUrl);
        var fullPath = Path.Combine(environment.WebRootPath, "uploads", "pets", fileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}

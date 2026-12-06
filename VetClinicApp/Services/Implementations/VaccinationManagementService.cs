using Microsoft.EntityFrameworkCore;
using VetClinicApp.Data;
using VetClinicApp.Entities;
using VetClinicApp.Models.Vaccinations;
using VetClinicApp.Models.Veterinarians;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Services.Implementations;

public sealed class VaccinationManagementService(ApplicationDbContext context) : IVaccinationService
{
    public async Task<VaccinationIndexViewModel> GetIndexAsync(
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        int? petId,
        bool upcomingOnly,
        string? searchTerm,
        CancellationToken ct = default)
    {
        var canSeeAll = isAdmin || isVeteriner;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var in30Days = today.AddDays(30);

        var baseScope = context.VaccinationRecords.AsNoTracking();
        var petsScope = context.Pets.AsNoTracking();

        if (!canSeeAll)
        {
            baseScope = baseScope.Where(vr => vr.Pet.OwnerId == actorUserId);
            petsScope = petsScope.Where(p => p.OwnerId == actorUserId);
        }

        var totalCount = await baseScope.CountAsync(ct);
        var dueWithin30DaysCount = await baseScope
            .CountAsync(vr => vr.NextDoseDate != null && vr.NextDoseDate >= today && vr.NextDoseDate <= in30Days, ct);
        var overdueCount = await baseScope
            .CountAsync(vr => vr.NextDoseDate != null && vr.NextDoseDate < today, ct);

        var filterablePets = await petsScope
            .OrderBy(p => p.Name)
            .Select(p => new SelectionOptionViewModel
            {
                Id = p.Id,
                Label = canSeeAll ? $"{p.Name} ({p.Species} — {p.Owner.FullName})" : $"{p.Name} ({p.Species})"
            })
            .ToListAsync(ct);

        var query = baseScope;

        if (petId.HasValue)
        {
            query = query.Where(vr => vr.PetId == petId.Value);
        }

        if (upcomingOnly)
        {
            query = query.Where(vr => vr.NextDoseDate != null);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(vr =>
                vr.VaccineName.ToLower().Contains(term) ||
                vr.Pet.Name.ToLower().Contains(term) ||
                (vr.Notes != null && vr.Notes.ToLower().Contains(term)) ||
                (canSeeAll && vr.Pet.Owner.FullName.ToLower().Contains(term)));
        }

        var orderedQuery = upcomingOnly
            ? query.OrderBy(vr => vr.NextDoseDate).ThenByDescending(vr => vr.AdministeredDate)
            : query.OrderByDescending(vr => vr.AdministeredDate).ThenBy(vr => vr.Pet.Name);

        var records = await orderedQuery
            .Select(vr => new VaccinationListItemViewModel
            {
                Id = vr.Id,
                PetId = vr.PetId,
                PetName = vr.Pet.Name,
                PetSpecies = vr.Pet.Species,
                OwnerFullName = vr.Pet.Owner.FullName,
                VaccineName = vr.VaccineName,
                AdministeredDate = vr.AdministeredDate,
                NextDoseDate = vr.NextDoseDate,
                VeterinarianName = vr.Veterinarian != null ? vr.Veterinarian.FullName : null,
                Notes = vr.Notes
            })
            .ToListAsync(ct);

        return new VaccinationIndexViewModel
        {
            SelectedPetId = petId,
            UpcomingOnly = upcomingOnly,
            SearchTerm = searchTerm,
            CanManage = canSeeAll,
            TotalCount = totalCount,
            DueWithin30DaysCount = dueWithin30DaysCount,
            OverdueCount = overdueCount,
            FilterablePets = filterablePets,
            Records = records
        };
    }

    public async Task<ServiceResult<VaccinationRecord>> GetDetailsAsync(
        int id,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        var record = await context.VaccinationRecords
            .AsNoTracking()
            .Include(vr => vr.Pet)
                .ThenInclude(p => p.Owner)
            .Include(vr => vr.Veterinarian)
            .FirstOrDefaultAsync(vr => vr.Id == id, ct);

        if (record is null)
        {
            return ServiceResult<VaccinationRecord>.NotFound("Aşı kaydı bulunamadı.");
        }

        if (!isAdmin && !isVeteriner && record.Pet.OwnerId != actorUserId)
        {
            return ServiceResult<VaccinationRecord>.Forbidden("Başka bir üyeye ait evcil hayvanın aşı kaydını görüntüleyemezsiniz.");
        }

        return ServiceResult<VaccinationRecord>.Ok(record);
    }

    public async Task<ServiceResult<IReadOnlyList<VaccinationRecord>>> GetScheduleByPetNameAsync(
        string ownerUserId,
        string petName,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(petName))
        {
            return ServiceResult<IReadOnlyList<VaccinationRecord>>.Fail("Evcil hayvan adı belirtilmelidir.");
        }

        var normalizedName = petName.Trim().ToLower();
        var pet = await context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.OwnerId == ownerUserId && p.Name.ToLower() == normalizedName, ct);

        if (pet is null)
        {
            return ServiceResult<IReadOnlyList<VaccinationRecord>>.NotFound(
                $"Hesabınıza kayıtlı '{petName}' isimli bir evcil hayvan bulunamadı.");
        }

        var records = await context.VaccinationRecords
            .AsNoTracking()
            .Include(vr => vr.Veterinarian)
            .Where(vr => vr.PetId == pet.Id)
            .OrderByDescending(vr => vr.AdministeredDate)
            .ToListAsync(ct);

        return ServiceResult<IReadOnlyList<VaccinationRecord>>.Ok(records);
    }

    public async Task PopulateFormOptionsAsync(
        VaccinationFormViewModel model,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        model.AvailablePets = await context.Pets
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new SelectionOptionViewModel
            {
                Id = p.Id,
                Label = $"{p.Name} ({p.Species})",
                SubLabel = $"Sahibi: {p.Owner.FullName}"
            })
            .ToListAsync(ct);

        model.AvailableVeterinarians = await context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive || v.Id == model.VeterinarianId)
            .OrderBy(v => v.FullName)
            .Select(v => new SelectionOptionViewModel
            {
                Id = v.Id,
                Label = v.FullName,
                SubLabel = v.Title
            })
            .ToListAsync(ct);

        if (isVeteriner && !model.VeterinarianId.HasValue)
        {
            var ownVetId = await context.Veterinarians
                .AsNoTracking()
                .Where(v => v.UserId == actorUserId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync(ct);

            model.VeterinarianId = ownVetId;
        }
    }

    public async Task<ServiceResult<VaccinationFormViewModel>> GetEditFormAsync(
        int id,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        if (!isAdmin && !isVeteriner)
        {
            return ServiceResult<VaccinationFormViewModel>.Forbidden("Aşı kaydı düzenleme yetkiniz bulunmamaktadır.");
        }

        var record = await context.VaccinationRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(vr => vr.Id == id, ct);

        if (record is null)
        {
            return ServiceResult<VaccinationFormViewModel>.NotFound("Aşı kaydı bulunamadı.");
        }

        var form = new VaccinationFormViewModel
        {
            Id = record.Id,
            PetId = record.PetId,
            VeterinarianId = record.VeterinarianId,
            VaccineName = record.VaccineName,
            AdministeredDate = record.AdministeredDate,
            NextDoseDate = record.NextDoseDate,
            Notes = record.Notes
        };

        await PopulateFormOptionsAsync(form, actorUserId, isAdmin, isVeteriner, ct);
        return ServiceResult<VaccinationFormViewModel>.Ok(form);
    }

    public async Task<ServiceResult<int>> CreateAsync(
        VaccinationFormViewModel model,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        if (!isAdmin && !isVeteriner)
        {
            return ServiceResult<int>.Forbidden("Aşı kaydı oluşturma yetkiniz bulunmamaktadır.");
        }

        var dateError = ValidateDates(model);
        if (dateError is not null)
        {
            return ServiceResult<int>.Fail(dateError);
        }

        var petExists = await context.Pets.AnyAsync(p => p.Id == model.PetId, ct);
        if (!petExists)
        {
            return ServiceResult<int>.Fail("Seçilen evcil hayvan sistemde bulunamadı.");
        }

        var resolvedVetId = await ResolveVeterinarianIdAsync(model.VeterinarianId, actorUserId, isVeteriner, ct);
        if (model.VeterinarianId.HasValue && !resolvedVetId.HasValue)
        {
            return ServiceResult<int>.Fail("Seçilen veteriner hekim bulunamadı.");
        }

        var record = new VaccinationRecord
        {
            PetId = model.PetId,
            VeterinarianId = resolvedVetId,
            VaccineName = model.VaccineName.Trim(),
            AdministeredDate = model.AdministeredDate,
            NextDoseDate = model.NextDoseDate,
            Notes = model.Notes?.Trim()
        };

        context.VaccinationRecords.Add(record);
        await context.SaveChangesAsync(ct);

        return ServiceResult<int>.Ok(record.Id);
    }

    public async Task<ServiceResult> UpdateAsync(
        int id,
        VaccinationFormViewModel model,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        if (!isAdmin && !isVeteriner)
        {
            return ServiceResult.Forbidden("Aşı kaydı güncelleme yetkiniz bulunmamaktadır.");
        }

        var record = await context.VaccinationRecords.FirstOrDefaultAsync(vr => vr.Id == id, ct);
        if (record is null)
        {
            return ServiceResult.NotFound("Güncellenmek istenen aşı kaydı bulunamadı.");
        }

        var dateError = ValidateDates(model);
        if (dateError is not null)
        {
            return ServiceResult.Fail(dateError);
        }

        var petExists = await context.Pets.AnyAsync(p => p.Id == model.PetId, ct);
        if (!petExists)
        {
            return ServiceResult.Fail("Seçilen evcil hayvan sistemde bulunamadı.");
        }

        var resolvedVetId = await ResolveVeterinarianIdAsync(model.VeterinarianId, actorUserId, isVeteriner, ct);
        if (model.VeterinarianId.HasValue && !resolvedVetId.HasValue)
        {
            return ServiceResult.Fail("Seçilen veteriner hekim bulunamadı.");
        }

        record.PetId = model.PetId;
        record.VeterinarianId = resolvedVetId;
        record.VaccineName = model.VaccineName.Trim();
        record.AdministeredDate = model.AdministeredDate;
        record.NextDoseDate = model.NextDoseDate;
        record.Notes = model.Notes?.Trim();

        await context.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var record = await context.VaccinationRecords.FirstOrDefaultAsync(vr => vr.Id == id, ct);
        if (record is null)
        {
            return ServiceResult.NotFound("Silinmek istenen aşı kaydı bulunamadı.");
        }

        context.VaccinationRecords.Remove(record);
        await context.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    private static string? ValidateDates(VaccinationFormViewModel model)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (model.AdministeredDate > today)
        {
            return "Aşının yapıldığı tarih bugünden ileri bir tarih olamaz.";
        }

        if (model.NextDoseDate.HasValue && model.NextDoseDate.Value <= model.AdministeredDate)
        {
            return "Bir sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.";
        }

        return null;
    }

    private async Task<int?> ResolveVeterinarianIdAsync(
        int? selectedVetId,
        string actorUserId,
        bool isVeteriner,
        CancellationToken ct)
    {
        if (selectedVetId.HasValue)
        {
            var exists = await context.Veterinarians.AnyAsync(v => v.Id == selectedVetId.Value, ct);
            return exists ? selectedVetId.Value : null;
        }

        if (isVeteriner)
        {
            return await context.Veterinarians
                .AsNoTracking()
                .Where(v => v.UserId == actorUserId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync(ct);
        }

        return null;
    }
}

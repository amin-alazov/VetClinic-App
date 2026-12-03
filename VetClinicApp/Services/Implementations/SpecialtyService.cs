using Microsoft.EntityFrameworkCore;
using VetClinicApp.Data;
using VetClinicApp.Entities;
using VetClinicApp.Models.Admin;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Services.Implementations;

public sealed class SpecialtyService(ApplicationDbContext context) : ISpecialtyService
{
    public async Task<IReadOnlyList<SpecialtyListItemViewModel>> GetAllAsync(CancellationToken ct = default)
    {
        return await context.Specialties
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new SpecialtyListItemViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                VeterinarianCount = s.VeterinarianSpecialties.Count
            })
            .ToListAsync(ct);
    }

    public async Task<Specialty?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default)
    {
        return await context.Specialties
            .AsNoTracking()
            .Include(s => s.VeterinarianSpecialties)
                .ThenInclude(vs => vs.Veterinarian)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<SpecialtyFormViewModel?> GetFormByIdAsync(int id, CancellationToken ct = default)
    {
        return await context.Specialties
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new SpecialtyFormViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description
            })
            .FirstOrDefaultAsync(ct);
    }

    public async Task<ServiceResult<int>> CreateAsync(SpecialtyFormViewModel model, CancellationToken ct = default)
    {
        var normalizedName = model.Name.Trim();
        var exists = await context.Specialties
            .AnyAsync(s => s.Name.ToLower() == normalizedName.ToLower(), ct);

        if (exists)
        {
            return ServiceResult<int>.Fail("Bu uzmanlık alanı zaten kayıtlıdır.");
        }

        var entity = new Specialty
        {
            Name = normalizedName,
            Description = model.Description?.Trim()
        };

        context.Specialties.Add(entity);
        await context.SaveChangesAsync(ct);

        return ServiceResult<int>.Ok(entity.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, SpecialtyFormViewModel model, CancellationToken ct = default)
    {
        var entity = await context.Specialties.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (entity is null)
        {
            return ServiceResult.Fail("Güncellenmek istenen uzmanlık alanı bulunamadı.");
        }

        var normalizedName = model.Name.Trim();
        var duplicateExists = await context.Specialties
            .AnyAsync(s => s.Id != id && s.Name.ToLower() == normalizedName.ToLower(), ct);

        if (duplicateExists)
        {
            return ServiceResult.Fail("Bu isimde başka bir uzmanlık alanı zaten mevcuttur.");
        }

        entity.Name = normalizedName;
        entity.Description = model.Description?.Trim();

        await context.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await context.Specialties.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (entity is null)
        {
            return ServiceResult.Fail("Silinmek istenen uzmanlık alanı bulunamadı.");
        }

        var assignedCount = await context.VeterinarianSpecialties
            .CountAsync(vs => vs.SpecialtyId == id, ct);

        if (assignedCount > 0)
        {
            return ServiceResult.Fail(
                $"Bu uzmanlık alanı şu anda {assignedCount} veteriner hekime tanımlı olduğu için silinemez. " +
                "Önce ilgili hekimlerin uzmanlık bilgilerini güncelleyiniz.");
        }

        context.Specialties.Remove(entity);
        await context.SaveChangesAsync(ct);

        return ServiceResult.Ok();
    }
}

using Microsoft.EntityFrameworkCore;
using VetClinicApp.Data;
using VetClinicApp.Entities;
using VetClinicApp.Models.Admin;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Services.Implementations;

public sealed class ServiceCatalogService(ApplicationDbContext context) : IServiceCatalogService
{
    public async Task<IReadOnlyList<Service>> GetActiveServicesAsync(CancellationToken ct = default)
    {
        return await context.Services
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Price)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ServiceListItemViewModel>> GetAllForAdminAsync(CancellationToken ct = default)
    {
        return await context.Services
            .AsNoTracking()
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.Name)
            .Select(s => new ServiceListItemViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive,
                VeterinarianCount = s.VeterinarianServices.Count,
                AppointmentCount = s.Appointments.Count
            })
            .ToListAsync(ct);
    }

    public async Task<Service?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default)
    {
        return await context.Services
            .AsNoTracking()
            .Include(s => s.VeterinarianServices)
                .ThenInclude(vs => vs.Veterinarian)
            .Include(s => s.Appointments)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<ServiceFormViewModel?> GetFormByIdAsync(int id, CancellationToken ct = default)
    {
        return await context.Services
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new ServiceFormViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .FirstOrDefaultAsync(ct);
    }

    public async Task<ServiceResult<int>> CreateAsync(ServiceFormViewModel model, CancellationToken ct = default)
    {
        var normalizedName = model.Name.Trim();
        var nameExists = await context.Services
            .AnyAsync(s => s.Name.ToLower() == normalizedName.ToLower(), ct);

        if (nameExists)
        {
            return ServiceResult<int>.Fail("Bu isimde bir hizmet zaten kayıtlıdır.");
        }

        var entity = new Service
        {
            Name = normalizedName,
            Description = model.Description?.Trim(),
            DurationMinutes = model.DurationMinutes,
            Price = model.Price,
            IsActive = model.IsActive
        };

        context.Services.Add(entity);
        await context.SaveChangesAsync(ct);

        return ServiceResult<int>.Ok(entity.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, ServiceFormViewModel model, CancellationToken ct = default)
    {
        var entity = await context.Services.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (entity is null)
        {
            return ServiceResult.Fail("Güncellenmek istenen hizmet bulunamadı.");
        }

        var normalizedName = model.Name.Trim();
        var duplicateExists = await context.Services
            .AnyAsync(s => s.Id != id && s.Name.ToLower() == normalizedName.ToLower(), ct);

        if (duplicateExists)
        {
            return ServiceResult.Fail("Bu isimde başka bir hizmet zaten mevcuttur.");
        }

        entity.Name = normalizedName;
        entity.Description = model.Description?.Trim();
        entity.DurationMinutes = model.DurationMinutes;
        entity.Price = model.Price;
        entity.IsActive = model.IsActive;

        await context.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await context.Services.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (entity is null)
        {
            return ServiceResult.Fail("Silinmek istenen hizmet bulunamadı.");
        }

        var hasAppointments = await context.Appointments
            .AnyAsync(a => a.ServiceId == id, ct);

        if (hasAppointments)
        {
            return ServiceResult.Fail(
                "Bu hizmete bağlı geçmiş veya aktif randevu kayıtları bulunduğu için hizmet silinemez. " +
                "Bunun yerine düzenleme ekranından hizmeti 'Pasif' duruma getirebilirsiniz.");
        }

        context.Services.Remove(entity);
        await context.SaveChangesAsync(ct);

        return ServiceResult.Ok();
    }
}

using Microsoft.EntityFrameworkCore;
using VetClinicApp.Data;
using VetClinicApp.Entities;
using VetClinicApp.Models.Admin;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Services.Implementations;

public sealed class ClinicSettingsService(ApplicationDbContext context) : IClinicSettingsService
{
    public async Task<ClinicSettings?> GetSettingsAsync(CancellationToken ct = default)
    {
        return await context.ClinicSettings
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<ClinicSettingsFormViewModel> GetFormAsync(CancellationToken ct = default)
    {
        var entity = await GetSettingsAsync(ct);
        if (entity is null)
        {
            return new ClinicSettingsFormViewModel();
        }

        return new ClinicSettingsFormViewModel
        {
            Id = entity.Id,
            Name = entity.Name,
            Address = entity.Address,
            Phone = entity.Phone,
            Email = entity.Email,
            Description = entity.Description,
            OpeningTime = entity.OpeningTime,
            ClosingTime = entity.ClosingTime,
            SlotIntervalMinutes = entity.SlotIntervalMinutes
        };
    }

    public async Task<ServiceResult> UpdateAsync(ClinicSettingsFormViewModel model, CancellationToken ct = default)
    {
        if (model.OpeningTime >= model.ClosingTime)
        {
            return ServiceResult.Fail("Klinik açılış saati, kapanış saatinden önce olmalıdır.");
        }

        var entity = await context.ClinicSettings
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(ct);

        if (entity is null)
        {
            entity = new ClinicSettings();
            context.ClinicSettings.Add(entity);
        }

        entity.Name = model.Name.Trim();
        entity.Address = model.Address.Trim();
        entity.Phone = model.Phone.Trim();
        entity.Email = model.Email?.Trim();
        entity.Description = model.Description?.Trim();
        entity.OpeningTime = model.OpeningTime;
        entity.ClosingTime = model.ClosingTime;
        entity.SlotIntervalMinutes = model.SlotIntervalMinutes;

        await context.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }
}

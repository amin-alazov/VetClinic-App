using VetClinicApp.Entities;
using VetClinicApp.Models.Admin;
using VetClinicApp.Services.Common;

namespace VetClinicApp.Services.Interfaces;

public interface IClinicSettingsService
{
    Task<ClinicSettings?> GetSettingsAsync(CancellationToken ct = default);

    Task<ClinicSettingsFormViewModel> GetFormAsync(CancellationToken ct = default);

    Task<ServiceResult> UpdateAsync(ClinicSettingsFormViewModel model, CancellationToken ct = default);
}

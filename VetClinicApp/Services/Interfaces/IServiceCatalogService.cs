using VetClinicApp.Entities;
using VetClinicApp.Models.Admin;
using VetClinicApp.Services.Common;

namespace VetClinicApp.Services.Interfaces;

public interface IServiceCatalogService
{
    Task<IReadOnlyList<Service>> GetActiveServicesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<ServiceListItemViewModel>> GetAllForAdminAsync(CancellationToken ct = default);

    Task<Service?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default);

    Task<ServiceFormViewModel?> GetFormByIdAsync(int id, CancellationToken ct = default);

    Task<ServiceResult<int>> CreateAsync(ServiceFormViewModel model, CancellationToken ct = default);

    Task<ServiceResult> UpdateAsync(int id, ServiceFormViewModel model, CancellationToken ct = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default);
}

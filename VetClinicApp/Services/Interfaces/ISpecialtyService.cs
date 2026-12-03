using VetClinicApp.Entities;
using VetClinicApp.Models.Admin;
using VetClinicApp.Services.Common;

namespace VetClinicApp.Services.Interfaces;

public interface ISpecialtyService
{
    Task<IReadOnlyList<SpecialtyListItemViewModel>> GetAllAsync(CancellationToken ct = default);

    Task<Specialty?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default);

    Task<SpecialtyFormViewModel?> GetFormByIdAsync(int id, CancellationToken ct = default);

    Task<ServiceResult<int>> CreateAsync(SpecialtyFormViewModel model, CancellationToken ct = default);

    Task<ServiceResult> UpdateAsync(int id, SpecialtyFormViewModel model, CancellationToken ct = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default);
}

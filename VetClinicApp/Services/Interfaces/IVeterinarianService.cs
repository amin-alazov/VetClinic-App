using VetClinicApp.Entities;
using VetClinicApp.Models.Veterinarians;
using VetClinicApp.Services.Common;

namespace VetClinicApp.Services.Interfaces;

public interface IVeterinarianService
{
    Task<IReadOnlyList<Veterinarian>> GetActiveShowcaseAsync(CancellationToken ct = default);

    Task<VeterinarianCatalogViewModel> GetCatalogAsync(
        int? specialtyId,
        int? serviceId,
        bool includeInactive,
        CancellationToken ct = default);

    Task<Veterinarian?> GetByIdWithDetailsAsync(int id, CancellationToken ct = default);

    Task<Veterinarian?> GetByUserIdWithDetailsAsync(string userId, CancellationToken ct = default);

    Task PopulateFormOptionsAsync(VeterinarianFormBaseViewModel model, CancellationToken ct = default);

    Task<VeterinarianEditViewModel?> GetEditFormAsync(int id, CancellationToken ct = default);

    Task<ServiceResult<int>> CreateAsync(VeterinarianCreateViewModel model, CancellationToken ct = default);

    Task<ServiceResult> UpdateAsync(int id, VeterinarianEditViewModel model, CancellationToken ct = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default);
}

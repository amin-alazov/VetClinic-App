using VetClinicApp.Entities;
using VetClinicApp.Models.Pets;
using VetClinicApp.Services.Common;

namespace VetClinicApp.Services.Interfaces;

public interface IPetService
{
    Task<PetIndexViewModel> GetPetsIndexAsync(
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        string? speciesFilter,
        string? searchTerm,
        CancellationToken ct = default);

    Task<IReadOnlyList<Pet>> GetOwnedPetsAsync(string ownerUserId, CancellationToken ct = default);

    Task<ServiceResult<Pet>> GetDetailsAsync(
        int petId,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task PopulateOwnerOptionsAsync(PetFormViewModel model, bool isAdmin, CancellationToken ct = default);

    Task<ServiceResult<PetFormViewModel>> GetEditFormAsync(
        int petId,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default);

    Task<ServiceResult<int>> CreateAsync(
        PetFormViewModel model,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default);

    Task<ServiceResult> UpdateAsync(
        int petId,
        PetFormViewModel model,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default);

    Task<ServiceResult<Pet>> GetForDeleteAsync(
        int petId,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default);

    Task<ServiceResult> DeleteAsync(
        int petId,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default);
}

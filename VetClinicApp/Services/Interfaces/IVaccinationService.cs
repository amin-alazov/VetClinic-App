using VetClinicApp.Entities;
using VetClinicApp.Models.Vaccinations;
using VetClinicApp.Services.Common;

namespace VetClinicApp.Services.Interfaces;

public interface IVaccinationService
{
    Task<VaccinationIndexViewModel> GetIndexAsync(
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        int? petId,
        bool upcomingOnly,
        string? searchTerm,
        CancellationToken ct = default);

    Task<ServiceResult<VaccinationRecord>> GetDetailsAsync(
        int id,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task<ServiceResult<IReadOnlyList<VaccinationRecord>>> GetScheduleByPetNameAsync(
        string ownerUserId,
        string petName,
        CancellationToken ct = default);

    Task PopulateFormOptionsAsync(
        VaccinationFormViewModel model,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task<ServiceResult<VaccinationFormViewModel>> GetEditFormAsync(
        int id,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task<ServiceResult<int>> CreateAsync(
        VaccinationFormViewModel model,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task<ServiceResult> UpdateAsync(
        int id,
        VaccinationFormViewModel model,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default);
}

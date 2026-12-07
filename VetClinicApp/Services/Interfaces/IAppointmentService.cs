using VetClinicApp.Entities;
using VetClinicApp.Entities.Enums;
using VetClinicApp.Models.Appointments;
using VetClinicApp.Services.Common;

namespace VetClinicApp.Services.Interfaces;

public interface IAppointmentService
{
    Task<ServiceResult<ServiceAvailabilityModel>> GetAvailableSlotsAsync(
        int serviceId,
        DateOnly date,
        int? excludeAppointmentId = null,
        CancellationToken ct = default);

    Task<AppointmentIndexViewModel> GetIndexAsync(
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        AppointmentStatus? statusFilter,
        DateOnly? dateFilter,
        string? searchTerm,
        CancellationToken ct = default);

    Task<ServiceResult<Appointment>> GetDetailsAsync(
        int id,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task PopulateBookingOptionsAsync(
        AppointmentBookingViewModel model,
        string actorUserId,
        bool isAdmin,
        int? excludeAppointmentId = null,
        CancellationToken ct = default);

    Task<ServiceResult<int>> CreateAsync(
        AppointmentBookingViewModel model,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default);

    Task<ServiceResult<AppointmentBookingViewModel>> GetEditFormAsync(
        int id,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default);

    Task<ServiceResult> RescheduleAsync(
        int id,
        AppointmentBookingViewModel model,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default);

    Task<ServiceResult> ApproveAsync(
        int id,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task<ServiceResult> RejectAsync(
        int id,
        string? reason,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task<ServiceResult> CancelAsync(
        int id,
        string? reason,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task<ServiceResult> CompleteAsync(
        int id,
        string? examinationNote,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task<ServiceResult> SaveExaminationNoteAsync(
        int id,
        string examinationNote,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default);
}

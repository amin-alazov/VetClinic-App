using VetClinicApp.Models.Appointments;

namespace VetClinicApp.Models.Admin;

public sealed class AdminDashboardViewModel
{
    public string ClinicName { get; init; } = string.Empty;
    public string ClinicHoursText { get; init; } = string.Empty;
    public int SlotIntervalMinutes { get; init; }

    public int ActiveServicesCount { get; init; }
    public int TotalSpecialtiesCount { get; init; }
    public int ActiveVeterinariansCount { get; init; }
    public int ActivePetsCount { get; init; }
    public int UpcomingVaccinations30Days { get; init; }

    public int PendingAppointmentsCount { get; init; }
    public int ApprovedAppointmentsCount { get; init; }
    public int CompletedAppointmentsCount { get; init; }
    public int TotalAppointmentsCount { get; init; }

    public decimal TotalRealizedRevenue { get; init; }
    public decimal TotalProjectedRevenue { get; init; }

    public IReadOnlyList<AppointmentListItemViewModel> PendingAppointments { get; init; } = [];
}

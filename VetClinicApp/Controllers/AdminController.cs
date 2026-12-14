using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.Entities.Enums;
using VetClinicApp.Models.Admin;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController(
    IClinicSettingsService clinicSettingsService,
    IServiceCatalogService serviceCatalogService,
    ISpecialtyService specialtyService,
    IVeterinarianService veterinarianService,
    IAppointmentService appointmentService,
    IReportService reportService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        var settings = await clinicSettingsService.GetFormAsync(ct);
        var activeServices = await serviceCatalogService.GetActiveServicesAsync(ct);
        var specialties = await specialtyService.GetAllAsync(ct);
        var activeVets = await veterinarianService.GetActiveShowcaseAsync(ct);
        var appointmentsIndex = await appointmentService.GetIndexAsync(
            userId,
            isAdmin: true,
            isVeteriner: false,
            statusFilter: null,
            dateFilter: null,
            searchTerm: null,
            ct);
        var reportResult = await reportService.GetClinicAnalyticsAsync(null, null, ct);
        var report = reportResult.Data;

        var viewModel = new AdminDashboardViewModel
        {
            ClinicName = settings.Name,
            ClinicHoursText = $"{settings.OpeningTime:HH\\:mm} – {settings.ClosingTime:HH\\:mm}",
            SlotIntervalMinutes = settings.SlotIntervalMinutes,
            ActiveServicesCount = activeServices.Count,
            TotalSpecialtiesCount = specialties.Count,
            ActiveVeterinariansCount = activeVets.Count,
            ActivePetsCount = report?.ActivePetsCount ?? 0,
            UpcomingVaccinations30Days = report?.UpcomingVaccinations30Days ?? 0,
            PendingAppointmentsCount = appointmentsIndex.PendingCount,
            ApprovedAppointmentsCount = appointmentsIndex.ApprovedCount,
            CompletedAppointmentsCount = appointmentsIndex.CompletedCount,
            TotalAppointmentsCount = appointmentsIndex.Appointments.Count,
            TotalRealizedRevenue = report?.TotalRealizedRevenue ?? 0m,
            TotalProjectedRevenue = report?.TotalProjectedRevenue ?? 0m,
            PendingAppointments = appointmentsIndex.Appointments
                .Where(a => a.Status == AppointmentStatus.Bekliyor)
                .OrderBy(a => a.StartDateTime)
                .Take(8)
                .ToList()
        };

        return View(viewModel);
    }
}

using Microsoft.EntityFrameworkCore;
using VetClinicApp.Data;
using VetClinicApp.DTOs;
using VetClinicApp.Entities.Enums;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Services.Implementations;

public sealed class ReportService(ApplicationDbContext context) : IReportService
{
    public async Task<ServiceResult<ClinicAnalyticsReportDto>> GetClinicAnalyticsAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken ct = default)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            return ServiceResult<ClinicAnalyticsReportDto>.Fail(
                "Başlangıç tarihi, bitiş tarihinden sonra olamaz.");
        }

        var appointmentsQuery = context.Appointments.AsNoTracking();

        if (fromDate.HasValue)
        {
            var startBoundary = DateTime.SpecifyKind(fromDate.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
            appointmentsQuery = appointmentsQuery.Where(a => a.StartDateTime >= startBoundary);
        }

        if (toDate.HasValue)
        {
            var endExclusive = DateTime.SpecifyKind(toDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
            appointmentsQuery = appointmentsQuery.Where(a => a.StartDateTime < endExclusive);
        }

        // LINQ GroupBy ile PostgreSQL tarafında Hizmet bazlı randevu ve gelir analizi
        var rawServiceGroups = await appointmentsQuery
            .Where(a => a.Status != AppointmentStatus.Reddedildi && a.Status != AppointmentStatus.IptalEdildi)
            .GroupBy(a => new { a.ServiceId, ServiceName = a.Service.Name })
            .Select(g => new
            {
                g.Key.ServiceId,
                g.Key.ServiceName,
                TotalAppointments = g.Count(),
                CompletedCount = g.Count(a => a.Status == AppointmentStatus.Tamamlandi),
                ApprovedCount = g.Count(a => a.Status == AppointmentStatus.Onaylandi),
                PendingCount = g.Count(a => a.Status == AppointmentStatus.Bekliyor),
                RealizedRevenue = g.Sum(a => a.Status == AppointmentStatus.Tamamlandi ? a.Price : 0m),
                ProjectedRevenue = g.Sum(a =>
                    a.Status == AppointmentStatus.Tamamlandi || a.Status == AppointmentStatus.Onaylandi ? a.Price : 0m)
            })
            .OrderByDescending(x => x.ProjectedRevenue)
            .ThenByDescending(x => x.TotalAppointments)
            .ToListAsync(ct);

        var revenueByService = rawServiceGroups
            .Select(x => new ServiceRevenueSummaryDto(
                x.ServiceId,
                x.ServiceName,
                x.TotalAppointments,
                x.CompletedCount,
                x.ApprovedCount,
                x.PendingCount,
                x.RealizedRevenue,
                x.ProjectedRevenue))
            .ToList();

        // LINQ GroupBy ile PostgreSQL tarafında Veteriner Hekim bazlı iş yükü ve gelir analizi
        var rawVetGroups = await appointmentsQuery
            .Where(a => a.Status != AppointmentStatus.Reddedildi && a.Status != AppointmentStatus.IptalEdildi)
            .GroupBy(a => new { a.VeterinarianId, a.Veterinarian.FullName, a.Veterinarian.Title })
            .Select(g => new
            {
                g.Key.VeterinarianId,
                g.Key.FullName,
                g.Key.Title,
                TotalAppointments = g.Count(),
                CompletedCount = g.Count(a => a.Status == AppointmentStatus.Tamamlandi),
                TotalMinutesBooked = g.Sum(a => a.DurationMinutes),
                RealizedRevenue = g.Sum(a => a.Status == AppointmentStatus.Tamamlandi ? a.Price : 0m)
            })
            .OrderByDescending(x => x.TotalAppointments)
            .ThenBy(x => x.FullName)
            .ToListAsync(ct);

        var workloadByVet = rawVetGroups
            .Select(x => new VeterinarianWorkloadSummaryDto(
                x.VeterinarianId,
                x.FullName,
                x.Title,
                x.TotalAppointments,
                x.CompletedCount,
                x.TotalMinutesBooked,
                x.RealizedRevenue))
            .ToList();

        var totalAppointments = await appointmentsQuery.CountAsync(ct);
        var completedAppointments = revenueByService.Sum(s => s.CompletedCount);
        var pendingAppointments = revenueByService.Sum(s => s.PendingCount);
        var totalRealized = revenueByService.Sum(s => s.RealizedRevenue);
        var totalProjected = revenueByService.Sum(s => s.ProjectedRevenue);

        var activePetsCount = await context.Pets.AsNoTracking().CountAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var in30Days = today.AddDays(30);
        var upcomingVaccinations = await context.VaccinationRecords
            .AsNoTracking()
            .CountAsync(vr => vr.NextDoseDate != null && vr.NextDoseDate >= today && vr.NextDoseDate <= in30Days, ct);

        var report = new ClinicAnalyticsReportDto(
            fromDate,
            toDate,
            totalAppointments,
            completedAppointments,
            pendingAppointments,
            activePetsCount,
            upcomingVaccinations,
            totalRealized,
            totalProjected,
            revenueByService,
            workloadByVet);

        return ServiceResult<ClinicAnalyticsReportDto>.Ok(report);
    }
}

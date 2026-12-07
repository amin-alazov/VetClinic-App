using VetClinicApp.DTOs;
using VetClinicApp.Services.Common;

namespace VetClinicApp.Services.Interfaces;

public interface IReportService
{
    Task<ServiceResult<ClinicAnalyticsReportDto>> GetClinicAnalyticsAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken ct = default);
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.DTOs;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class ReportsController(IReportService reportService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? from = null, DateOnly? to = null, CancellationToken ct = default)
    {
        var result = await reportService.GetClinicAnalyticsAsync(from, to, ct);
        if (!result.IsSuccess)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            var fallback = await reportService.GetClinicAnalyticsAsync(null, null, ct);
            return View(fallback.Data!);
        }

        return View(result.Data ?? new ClinicAnalyticsReportDto(null, null, 0, 0, 0, 0, 0, 0m, 0m, [], []));
    }
}

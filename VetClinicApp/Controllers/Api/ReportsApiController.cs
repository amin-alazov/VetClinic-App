using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.DTOs;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers.Api;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = AppRoles.Admin)]
public sealed class ReportsApiController(IReportService reportService) : ControllerBase
{
    [HttpGet("clinic-summary")]
    public async Task<ActionResult<ClinicAnalyticsReportDto>> GetClinicSummary(
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        CancellationToken ct = default)
    {
        var result = await reportService.GetClinicAnalyticsAsync(from, to, ct);
        if (!result.IsSuccess)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Rapor Parametre Hatası",
                Detail = result.ErrorMessage,
                Status = StatusCodes.Status400BadRequest
            });
        }

        return Ok(result.Data);
    }
}

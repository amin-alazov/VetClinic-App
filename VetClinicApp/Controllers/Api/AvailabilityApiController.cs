using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.DTOs;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers.Api;

[ApiController]
[Route("api/availability")]
public sealed class AvailabilityApiController(
    IServiceCatalogService serviceCatalogService,
    IAppointmentService appointmentService) : ControllerBase
{
    [HttpGet("services")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ServiceDto>>> GetActiveServices(CancellationToken ct)
    {
        var services = await serviceCatalogService.GetActiveServicesAsync(ct);
        var dtos = services
            .Select(s => new ServiceDto(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price))
            .ToList();

        return Ok(dtos);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ServiceAvailabilityResponseDto>> GetAvailableSlots(
        [FromQuery] int serviceId,
        [FromQuery] DateOnly date,
        [FromQuery] int? excludeAppointmentId = null,
        CancellationToken ct = default)
    {
        if (serviceId <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Geçersiz Parametre",
                Detail = "Geçerli bir hizmet ID (serviceId) belirtilmelidir.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var result = await appointmentService.GetAvailableSlotsAsync(serviceId, date, excludeAppointmentId, ct);
        if (!result.IsSuccess)
        {
            return result.ErrorType switch
            {
                ServiceErrorType.NotFound => NotFound(new ProblemDetails
                {
                    Title = "Hizmet Bulunamadı",
                    Detail = result.ErrorMessage,
                    Status = StatusCodes.Status404NotFound
                }),
                _ => BadRequest(new ProblemDetails
                {
                    Title = "Müsaitlik Sorgulanamadı",
                    Detail = result.ErrorMessage,
                    Status = StatusCodes.Status400BadRequest
                })
            };
        }

        var data = result.Data!;
        var response = new ServiceAvailabilityResponseDto(
            data.ServiceId,
            data.ServiceName,
            data.DurationMinutes,
            data.Price,
            data.Date,
            data.Date.DayOfWeek.ToTurkishName(),
            data.Veterinarians
                .Select(v => new VeterinarianAvailabilityDto(
                    v.VeterinarianId,
                    v.FullName,
                    v.Title,
                    v.Specialties,
                    v.IsWorkingOnDate,
                    v.WorkingHoursText,
                    v.AvailableSlots
                        .Select(slot => new TimeSlotDto(
                            slot.StartDateTime,
                            slot.EndDateTime,
                            slot.StartTimeText,
                            slot.RangeText))
                        .ToList()))
                .ToList());

        return Ok(response);
    }
}

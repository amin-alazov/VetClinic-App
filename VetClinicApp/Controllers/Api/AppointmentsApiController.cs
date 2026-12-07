using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.DTOs;
using VetClinicApp.Entities;
using VetClinicApp.Models.Appointments;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize]
public sealed class AppointmentsApiController(IAppointmentService appointmentService) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentResponseDto>> GetById(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var result = await appointmentService.GetDetailsAsync(id, userId, isAdmin, isVeteriner, ct);
        if (!result.IsSuccess)
        {
            return MapErrorToProblem(result);
        }

        return Ok(MapToDto(result.Data!));
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<ActionResult<AppointmentResponseDto>> Create(
        [FromBody] CreateAppointmentRequestDto request,
        CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var bookingModel = new AppointmentBookingViewModel
        {
            PetId = request.PetId,
            ServiceId = request.ServiceId,
            VeterinarianId = request.VeterinarianId,
            AppointmentDate = DateOnly.FromDateTime(request.StartDateTime),
            StartTime = TimeOnly.FromDateTime(request.StartDateTime),
            OwnerNotes = request.OwnerNotes
        };

        var createResult = await appointmentService.CreateAsync(bookingModel, userId, isAdmin, ct);
        if (!createResult.IsSuccess)
        {
            return MapErrorToProblem(createResult);
        }

        var createdResult = await appointmentService.GetDetailsAsync(
            createResult.Data,
            userId,
            isAdmin,
            isVeteriner: false,
            ct);

        var dto = MapToDto(createdResult.Data!);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    private static AppointmentResponseDto MapToDto(Appointment appt) =>
        new(
            appt.Id,
            appt.PetId,
            appt.Pet.Name,
            appt.ServiceId,
            appt.Service.Name,
            appt.VeterinarianId,
            appt.Veterinarian.FullName,
            appt.StartDateTime,
            appt.EndDateTime,
            appt.DurationMinutes,
            appt.Price,
            appt.Status.ToString(),
            appt.OwnerNotes,
            appt.ExaminationNote);

    private ActionResult MapErrorToProblem(ServiceResult result) => result.ErrorType switch
    {
        ServiceErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
        {
            Title = "Erişim Engellendi",
            Detail = result.ErrorMessage,
            Status = StatusCodes.Status403Forbidden
        }),
        ServiceErrorType.NotFound => NotFound(new ProblemDetails
        {
            Title = "Kayıt Bulunamadı",
            Detail = result.ErrorMessage,
            Status = StatusCodes.Status404NotFound
        }),
        _ => BadRequest(new ProblemDetails
        {
            Title = "Randevu İşlemi Başarısız",
            Detail = result.ErrorMessage,
            Status = StatusCodes.Status400BadRequest
        })
    };
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.DTOs;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers.Api;

[ApiController]
[Route("api/pets")]
[Authorize]
public sealed class PetsApiController(IPetService petService) : ControllerBase
{
    [HttpGet("{petId:int}/vaccinations")]
    public async Task<ActionResult<IReadOnlyList<VaccinationDto>>> GetPetVaccinations(
        int petId,
        [FromQuery] bool upcomingOnly = false,
        CancellationToken ct = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var petResult = await petService.GetDetailsAsync(petId, userId, isAdmin, isVeteriner, ct);
        if (!petResult.IsSuccess)
        {
            return petResult.ErrorType switch
            {
                ServiceErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
                {
                    Title = "Erişim Engellendi",
                    Detail = petResult.ErrorMessage,
                    Status = StatusCodes.Status403Forbidden
                }),
                ServiceErrorType.NotFound => NotFound(new ProblemDetails
                {
                    Title = "Evcil Hayvan Bulunamadı",
                    Detail = petResult.ErrorMessage,
                    Status = StatusCodes.Status404NotFound
                }),
                _ => BadRequest(new ProblemDetails
                {
                    Title = "Geçersiz İstek",
                    Detail = petResult.ErrorMessage,
                    Status = StatusCodes.Status400BadRequest
                })
            };
        }

        var pet = petResult.Data!;
        var today = DateOnly.FromDateTime(DateTime.Today);

        var records = pet.VaccinationRecords.AsEnumerable();
        if (upcomingOnly)
        {
            records = records
                .Where(vr => vr.NextDoseDate.HasValue && vr.NextDoseDate.Value >= today)
                .OrderBy(vr => vr.NextDoseDate);
        }
        else
        {
            records = records.OrderByDescending(vr => vr.AdministeredDate);
        }

        var dtos = records
            .Select(vr =>
            {
                int? daysLeft = vr.NextDoseDate.HasValue
                    ? vr.NextDoseDate.Value.DayNumber - today.DayNumber
                    : null;

                var statusLabel = daysLeft switch
                {
                    null => "Tek Doz / Tamamlandı",
                    < 0 => $"Gecikti ({Math.Abs(daysLeft.Value)} gün)",
                    0 => "Bugün!",
                    <= 30 => $"Yaklaşıyor ({daysLeft.Value} gün kaldı)",
                    _ => "Planlandı"
                };

                return new VaccinationDto(
                    vr.Id,
                    pet.Id,
                    pet.Name,
                    vr.VaccineName,
                    vr.AdministeredDate,
                    vr.NextDoseDate,
                    daysLeft,
                    statusLabel,
                    vr.Veterinarian?.FullName,
                    vr.Notes);
            })
            .ToList();

        return Ok(dtos);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.DTOs;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
public sealed class VeterinariansApiController(IVeterinarianService veterinarianService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<VeterinarianSummaryDto>>> GetAll(
        [FromQuery] int? specialtyId = null,
        [FromQuery] int? serviceId = null,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var catalog = await veterinarianService.GetCatalogAsync(specialtyId, serviceId, includeInactive: isAdmin, ct);

        var query = catalog.Veterinarians.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(v =>
                v.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (v.Title is not null && v.Title.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                v.Specialties.Any(s => s.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                v.Services.Any(s => s.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        var dtos = query
            .Select(v => new VeterinarianSummaryDto(
                v.Id,
                v.FullName,
                v.Title,
                v.Phone,
                v.IsActive,
                v.Specialties,
                v.Services,
                v.WorkingDaysCount))
            .ToList();

        return Ok(dtos);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<VeterinarianDetailDto>> GetById(int id, CancellationToken ct)
    {
        var vet = await veterinarianService.GetByIdWithDetailsAsync(id, ct);
        if (vet is null || (!vet.IsActive && !User.IsInRole(AppRoles.Admin)))
        {
            return NotFound(new ProblemDetails
            {
                Title = "Veteriner Hekim Bulunamadı",
                Detail = $"ID={id} olan aktif bir veteriner hekim bulunamadı.",
                Status = StatusCodes.Status404NotFound
            });
        }

        var schedule = DayOfWeekExtensions.OrderedWeekDays
            .Select(day =>
            {
                var slot = vet.Availabilities.FirstOrDefault(a => a.DayOfWeek == day);
                var isWorking = slot?.IsWorkingDay == true;
                var hours = isWorking && slot is not null
                    ? $"{slot.StartTime:HH\\:mm} – {slot.EndTime:HH\\:mm}"
                    : "İzinli";
                return new VeterinarianScheduleDayDto(day.ToTurkishName(), isWorking, hours);
            })
            .ToList();

        var dto = new VeterinarianDetailDto(
            vet.Id,
            vet.FullName,
            vet.Title,
            vet.Biography,
            vet.Phone,
            vet.IsActive,
            vet.VeterinarianSpecialties.Select(vs => vs.Specialty.Name).OrderBy(n => n).ToList(),
            vet.VeterinarianServices.Select(vs => vs.Service.Name).OrderBy(n => n).ToList(),
            schedule);

        return Ok(dto);
    }
}

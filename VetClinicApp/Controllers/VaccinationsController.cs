using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.Models.Vaccinations;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers;

[Authorize]
public class VaccinationsController(IVaccinationService vaccinationService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? petId, bool upcomingOnly = false, string? q = null, CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var viewModel = await vaccinationService.GetIndexAsync(userId, isAdmin, isVeteriner, petId, upcomingOnly, q, ct);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var result = await vaccinationService.GetDetailsAsync(id, userId, isAdmin, isVeteriner, ct);
        if (!result.IsSuccess)
        {
            return MapFailureResult(result);
        }

        return View(result.Data);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    public async Task<IActionResult> Create(int? petId = null, CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var model = new VaccinationFormViewModel
        {
            PetId = petId ?? 0,
            AdministeredDate = DateOnly.FromDateTime(DateTime.Today)
        };

        await vaccinationService.PopulateFormOptionsAsync(model, userId, isAdmin, isVeteriner, ct);
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        if (!ModelState.IsValid)
        {
            await vaccinationService.PopulateFormOptionsAsync(model, userId, isAdmin, isVeteriner, ct);
            return View(model);
        }

        var result = await vaccinationService.CreateAsync(model, userId, isAdmin, isVeteriner, ct);
        if (!result.IsSuccess)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return MapFailureResult(result);
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await vaccinationService.PopulateFormOptionsAsync(model, userId, isAdmin, isVeteriner, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.VaccineName}' aşı kaydı başarıyla oluşturuldu.";
        return RedirectToAction("Details", "Pets", new { id = model.PetId });
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var result = await vaccinationService.GetEditFormAsync(id, userId, isAdmin, isVeteriner, ct);
        if (!result.IsSuccess)
        {
            return MapFailureResult(result);
        }

        return View(result.Data);
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        if (!ModelState.IsValid)
        {
            await vaccinationService.PopulateFormOptionsAsync(model, userId, isAdmin, isVeteriner, ct);
            return View(model);
        }

        var result = await vaccinationService.UpdateAsync(id, model, userId, isAdmin, isVeteriner, ct);
        if (!result.IsSuccess)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return MapFailureResult(result);
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await vaccinationService.PopulateFormOptionsAsync(model, userId, isAdmin, isVeteriner, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.VaccineName}' aşı kaydı başarıyla güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var result = await vaccinationService.GetDetailsAsync(id, userId, isAdmin, isVeteriner, ct);
        if (!result.IsSuccess)
        {
            return MapFailureResult(result);
        }

        return View(result.Data);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Veteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct)
    {
        var result = await vaccinationService.DeleteAsync(id, ct);
        if (!result.IsSuccess)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return MapFailureResult(result);
            }

            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["SuccessMessage"] = "Aşı kaydı başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("Oturum bilgisi doğrulanamadı.");

    private IActionResult MapFailureResult(ServiceResult result) => result.ErrorType switch
    {
        ServiceErrorType.Forbidden => Forbid(),
        ServiceErrorType.NotFound => NotFound(),
        _ => BadRequest(result.ErrorMessage)
    };
}

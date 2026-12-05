using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.Models.Pets;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers;

[Authorize]
public class PetsController(IPetService petService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? species, string? q, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var viewModel = await petService.GetPetsIndexAsync(userId, isAdmin, isVeteriner, species, q, ct);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var result = await petService.GetDetailsAsync(id, userId, isAdmin, isVeteriner, ct);
        if (!result.IsSuccess)
        {
            return MapFailureResult(result);
        }

        return View(result.Data);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var model = new PetFormViewModel
        {
            SelectedOwnerId = GetCurrentUserId()
        };

        await petService.PopulateOwnerOptionsAsync(model, isAdmin, ct);
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        if (!ModelState.IsValid)
        {
            await petService.PopulateOwnerOptionsAsync(model, isAdmin, ct);
            return View(model);
        }

        var result = await petService.CreateAsync(model, userId, isAdmin, ct);
        if (!result.IsSuccess)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return MapFailureResult(result);
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await petService.PopulateOwnerOptionsAsync(model, isAdmin, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.Name}' isimli evcil hayvan kaydı başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Details), new { id = result.Data });
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var result = await petService.GetEditFormAsync(id, userId, isAdmin, ct);
        if (!result.IsSuccess)
        {
            return MapFailureResult(result);
        }

        return View(result.Data);
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        if (!ModelState.IsValid)
        {
            var existing = await petService.GetEditFormAsync(id, userId, isAdmin, ct);
            if (!existing.IsSuccess)
            {
                return MapFailureResult(existing);
            }

            model.ExistingPhotoUrl = existing.Data?.ExistingPhotoUrl;
            await petService.PopulateOwnerOptionsAsync(model, isAdmin, ct);
            return View(model);
        }

        var result = await petService.UpdateAsync(id, model, userId, isAdmin, ct);
        if (!result.IsSuccess)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return MapFailureResult(result);
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            var existing = await petService.GetEditFormAsync(id, userId, isAdmin, ct);
            model.ExistingPhotoUrl = existing.Data?.ExistingPhotoUrl;
            await petService.PopulateOwnerOptionsAsync(model, isAdmin, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.Name}' evcil hayvan profili başarıyla güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var result = await petService.GetForDeleteAsync(id, userId, isAdmin, ct);
        if (!result.IsSuccess)
        {
            return MapFailureResult(result);
        }

        return View(result.Data);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var result = await petService.DeleteAsync(id, userId, isAdmin, ct);
        if (!result.IsSuccess)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return MapFailureResult(result);
            }

            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["SuccessMessage"] = "Evcil hayvan kaydı başarıyla silindi.";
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

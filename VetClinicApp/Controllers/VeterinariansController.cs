using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.Models.Veterinarians;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers;

public class VeterinariansController(IVeterinarianService veterinarianService) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(int? specialtyId, int? serviceId, CancellationToken ct)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var viewModel = await veterinarianService.GetCatalogAsync(specialtyId, serviceId, includeInactive: isAdmin, ct);
        return View(viewModel);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var vet = await veterinarianService.GetByIdWithDetailsAsync(id, ct);
        if (vet is null)
        {
            return NotFound();
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!vet.IsActive && !User.IsInRole(AppRoles.Admin) && vet.UserId != currentUserId)
        {
            return NotFound();
        }

        return View(vet);
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Veteriner)]
    public async Task<IActionResult> MySchedule(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var vet = await veterinarianService.GetByUserIdWithDetailsAsync(userId, ct);
        if (vet is null)
        {
            TempData["ErrorMessage"] = "Hesabınıza bağlı bir veteriner hekim profili bulunamadı.";
            return RedirectToAction("Index", "Home");
        }

        return View("Details", vet);
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var model = new VeterinarianCreateViewModel();
        await veterinarianService.PopulateFormOptionsAsync(model, ct);
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            await veterinarianService.PopulateFormOptionsAsync(model, ct);
            return View(model);
        }

        var result = await veterinarianService.CreateAsync(model, ct);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await veterinarianService.PopulateFormOptionsAsync(model, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.FullName}' isimli veteriner hekim ve kullanıcı hesabı başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var model = await veterinarianService.GetEditFormAsync(id, ct);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianEditViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            var existing = await veterinarianService.GetEditFormAsync(id, ct);
            model.ExistingPhotoUrl = existing?.ExistingPhotoUrl;
            await veterinarianService.PopulateFormOptionsAsync(model, ct);
            return View(model);
        }

        var result = await veterinarianService.UpdateAsync(id, model, ct);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            var existing = await veterinarianService.GetEditFormAsync(id, ct);
            model.ExistingPhotoUrl = existing?.ExistingPhotoUrl;
            await veterinarianService.PopulateFormOptionsAsync(model, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.FullName}' hekim profili ve çalışma takvimi başarıyla güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var vet = await veterinarianService.GetByIdWithDetailsAsync(id, ct);
        if (vet is null)
        {
            return NotFound();
        }

        return View(vet);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = AppRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct)
    {
        var result = await veterinarianService.DeleteAsync(id, ct);
        if (!result.IsSuccess)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["SuccessMessage"] = "Veteriner hekim profili ve bağlı kullanıcı hesabı başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }
}

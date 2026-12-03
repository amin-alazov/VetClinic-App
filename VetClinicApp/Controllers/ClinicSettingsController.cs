using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.Models.Admin;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class ClinicSettingsController(IClinicSettingsService clinicSettingsService) : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(Edit));

    [HttpGet]
    public async Task<IActionResult> Edit(CancellationToken ct)
    {
        var model = await clinicSettingsService.GetFormAsync(ct);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ClinicSettingsFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await clinicSettingsService.UpdateAsync(model, ct);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = "Klinik bilgileri ve çalışma saatleri başarıyla güncellendi.";
        return RedirectToAction(nameof(Edit));
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.Models.Admin;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class SpecialtiesController(ISpecialtyService specialtyService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var specialties = await specialtyService.GetAllAsync(ct);
        return View(specialties);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var specialty = await specialtyService.GetByIdWithDetailsAsync(id, ct);
        if (specialty is null)
        {
            return NotFound();
        }

        return View(specialty);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new SpecialtyFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecialtyFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await specialtyService.CreateAsync(model, ct);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.Name}' uzmanlık alanı başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var model = await specialtyService.GetFormByIdAsync(id, ct);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SpecialtyFormViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await specialtyService.UpdateAsync(id, model, ct);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return View(model);
        }

        TempData["SuccessMessage"] = $"'{model.Name}' uzmanlık alanı başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var specialty = await specialtyService.GetByIdWithDetailsAsync(id, ct);
        if (specialty is null)
        {
            return NotFound();
        }

        return View(specialty);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct)
    {
        var result = await specialtyService.DeleteAsync(id, ct);
        if (!result.IsSuccess)
        {
            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["SuccessMessage"] = "Uzmanlık alanı kaydı başarıyla silindi.";
        return RedirectToAction(nameof(Index));
    }
}

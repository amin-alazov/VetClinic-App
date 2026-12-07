using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.Constants;
using VetClinicApp.Entities.Enums;
using VetClinicApp.Models.Appointments;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers;

[Authorize]
public class AppointmentsController(IAppointmentService appointmentService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        AppointmentStatus? status = null,
        DateOnly? date = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var viewModel = await appointmentService.GetIndexAsync(userId, isAdmin, isVeteriner, status, date, q, ct);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isVeteriner = User.IsInRole(AppRoles.Veteriner);

        var result = await appointmentService.GetDetailsAsync(id, userId, isAdmin, isVeteriner, ct);
        if (!result.IsSuccess)
        {
            return MapFailureResult(result);
        }

        return View(result.Data);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Create(
        int? petId = null,
        int? serviceId = null,
        int? veterinarianId = null,
        DateOnly? date = null,
        CancellationToken ct = default)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var model = new AppointmentBookingViewModel
        {
            PetId = petId ?? 0,
            ServiceId = serviceId ?? 0,
            VeterinarianId = veterinarianId ?? 0,
            AppointmentDate = date ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            StartTime = new TimeOnly(10, 0)
        };

        await appointmentService.PopulateBookingOptionsAsync(model, userId, isAdmin, ct: ct);

        if (!isAdmin && model.AvailablePets.Count == 0)
        {
            TempData["ErrorMessage"] = "Randevu oluşturabilmek için önce en az bir evcil hayvan kaydı eklemelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentBookingViewModel model, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        if (!ModelState.IsValid)
        {
            await appointmentService.PopulateBookingOptionsAsync(model, userId, isAdmin, ct: ct);
            return View(model);
        }

        var result = await appointmentService.CreateAsync(model, userId, isAdmin, ct);
        if (!result.IsSuccess)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return MapFailureResult(result);
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await appointmentService.PopulateBookingOptionsAsync(model, userId, isAdmin, ct: ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu. Hekim veya yönetici onayından sonra kesinleşecektir.";
        return RedirectToAction(nameof(Details), new { id = result.Data });
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        var result = await appointmentService.GetEditFormAsync(id, userId, isAdmin, ct);
        if (!result.IsSuccess)
        {
            if (result.ErrorType == ServiceErrorType.Validation)
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
                return RedirectToAction(nameof(Details), new { id });
            }

            return MapFailureResult(result);
        }

        return View(result.Data);
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Uye},{AppRoles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentBookingViewModel model, CancellationToken ct)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);

        if (!ModelState.IsValid)
        {
            await appointmentService.PopulateBookingOptionsAsync(model, userId, isAdmin, excludeAppointmentId: id, ct);
            return View(model);
        }

        var result = await appointmentService.RescheduleAsync(id, model, userId, isAdmin, ct);
        if (!result.IsSuccess)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return MapFailureResult(result);
            }

            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await appointmentService.PopulateBookingOptionsAsync(model, userId, isAdmin, excludeAppointmentId: id, ct);
            return View(model);
        }

        TempData["SuccessMessage"] = "Randevu bilgileri başarıyla güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Veteriner},{AppRoles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, CancellationToken ct)
    {
        var result = await appointmentService.ApproveAsync(
            id,
            GetCurrentUserId(),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.Veteriner),
            ct);

        return HandleWorkflowTransition(id, result, "Randevu onaylandı.");
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Veteriner},{AppRoles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason, CancellationToken ct)
    {
        var result = await appointmentService.RejectAsync(
            id,
            reason,
            GetCurrentUserId(),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.Veteriner),
            ct);

        return HandleWorkflowTransition(id, result, "Randevu talebi reddedildi.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason, CancellationToken ct)
    {
        var result = await appointmentService.CancelAsync(
            id,
            reason,
            GetCurrentUserId(),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.Veteriner),
            ct);

        return HandleWorkflowTransition(id, result, "Randevu iptal edildi.");
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Veteriner},{AppRoles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string? examinationNote, CancellationToken ct)
    {
        var result = await appointmentService.CompleteAsync(
            id,
            examinationNote,
            GetCurrentUserId(),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.Veteriner),
            ct);

        return HandleWorkflowTransition(id, result, "Randevu tamamlandı olarak işaretlendi.");
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Veteriner},{AppRoles.Admin}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveExaminationNote(int id, string examinationNote, CancellationToken ct)
    {
        var result = await appointmentService.SaveExaminationNoteAsync(
            id,
            examinationNote,
            GetCurrentUserId(),
            User.IsInRole(AppRoles.Admin),
            User.IsInRole(AppRoles.Veteriner),
            ct);

        return HandleWorkflowTransition(id, result, "Hekim muayene notu başarıyla kaydedildi.");
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await appointmentService.GetDetailsAsync(id, GetCurrentUserId(), isAdmin: true, isVeteriner: false, ct);
        if (!result.IsSuccess)
        {
            return MapFailureResult(result);
        }

        return View(result.Data);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = AppRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct)
    {
        var result = await appointmentService.DeleteAsync(id, ct);
        if (!result.IsSuccess)
        {
            return MapFailureResult(result);
        }

        TempData["SuccessMessage"] = "Randevu kaydı sistemden kalıcı olarak silindi.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult HandleWorkflowTransition(int id, ServiceResult result, string successMessage)
    {
        if (!result.IsSuccess)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return MapFailureResult(result);
            }

            TempData["ErrorMessage"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = successMessage;
        return RedirectToAction(nameof(Details), new { id });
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

using System.Data;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Constants;
using VetClinicApp.Data;
using VetClinicApp.Entities;
using VetClinicApp.Entities.Enums;
using VetClinicApp.Models.Appointments;
using VetClinicApp.Models.Veterinarians;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Services.Implementations;

public sealed class AppointmentManagementService(
    ApplicationDbContext context,
    IClinicSettingsService clinicSettingsService) : IAppointmentService
{
    public async Task<ServiceResult<ServiceAvailabilityModel>> GetAvailableSlotsAsync(
        int serviceId,
        DateOnly date,
        int? excludeAppointmentId = null,
        CancellationToken ct = default)
    {
        var service = await context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive, ct);

        if (service is null)
        {
            return ServiceResult<ServiceAvailabilityModel>.NotFound("Seçilen hizmet bulunamadı veya şu anda aktif değil.");
        }

        if (date < DateOnly.FromDateTime(DateTime.Today))
        {
            return ServiceResult<ServiceAvailabilityModel>.Fail("Geçmiş bir tarih için müsait randevu saati sorgulanamaz.");
        }

        var clinic = await clinicSettingsService.GetSettingsAsync(ct);
        var clinicOpen = clinic?.OpeningTime ?? new TimeOnly(9, 0);
        var clinicClose = clinic?.ClosingTime ?? new TimeOnly(18, 0);
        var stepMinutes = clinic is { SlotIntervalMinutes: >= 10 } ? clinic.SlotIntervalMinutes : 30;

        var eligibleVets = await context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive && v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            .Include(v => v.Availabilities)
            .Include(v => v.VeterinarianSpecialties)
                .ThenInclude(vs => vs.Specialty)
            .OrderBy(v => v.FullName)
            .ToListAsync(ct);

        var vetIds = eligibleVets.Select(v => v.Id).ToList();
        var dayStart = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        var dayEnd = DateTime.SpecifyKind(date.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);

        var activeBookingsQuery = context.Appointments
            .AsNoTracking()
            .Where(a =>
                vetIds.Contains(a.VeterinarianId) &&
                a.Status != AppointmentStatus.Reddedildi &&
                a.Status != AppointmentStatus.IptalEdildi &&
                a.StartDateTime < dayEnd &&
                a.EndDateTime > dayStart);

        if (excludeAppointmentId.HasValue)
        {
            activeBookingsQuery = activeBookingsQuery.Where(a => a.Id != excludeAppointmentId.Value);
        }

        var activeBookings = await activeBookingsQuery
            .Select(a => new { a.VeterinarianId, a.StartDateTime, a.EndDateTime })
            .ToListAsync(ct);

        var bookingsByVet = activeBookings.ToLookup(b => b.VeterinarianId);
        var nowLocal = DateTime.Now;
        var vetSlotModels = new List<VeterinarianDailySlotsModel>();

        foreach (var vet in eligibleVets)
        {
            var avail = vet.Availabilities.FirstOrDefault(a => a.DayOfWeek == date.DayOfWeek);
            var specialties = vet.VeterinarianSpecialties
                .OrderBy(vs => vs.Specialty.Name)
                .Select(vs => vs.Specialty.Name)
                .ToList();

            if (avail is null || !avail.IsWorkingDay)
            {
                vetSlotModels.Add(new VeterinarianDailySlotsModel
                {
                    VeterinarianId = vet.Id,
                    FullName = vet.FullName,
                    Title = vet.Title,
                    Specialties = specialties,
                    IsWorkingOnDate = false,
                    WorkingHoursText = "İzinli / Görevli Değil",
                    AvailableSlots = []
                });
                continue;
            }

            var effectiveOpen = avail.StartTime > clinicOpen ? avail.StartTime : clinicOpen;
            var effectiveClose = avail.EndTime < clinicClose ? avail.EndTime : clinicClose;

            var slots = new List<AvailableTimeSlotModel>();
            if (effectiveOpen < effectiveClose)
            {
                var windowStart = DateTime.SpecifyKind(date.ToDateTime(effectiveOpen), DateTimeKind.Unspecified);
                var windowEnd = DateTime.SpecifyKind(date.ToDateTime(effectiveClose), DateTimeKind.Unspecified);
                var vetBookings = bookingsByVet[vet.Id].ToList();

                for (var slotStart = windowStart;
                     slotStart.AddMinutes(service.DurationMinutes) <= windowEnd;
                     slotStart = slotStart.AddMinutes(stepMinutes))
                {
                    if (slotStart <= nowLocal)
                    {
                        continue;
                    }

                    var slotEnd = slotStart.AddMinutes(service.DurationMinutes);
                    var hasOverlap = vetBookings.Any(b => slotStart < b.EndDateTime && b.StartDateTime < slotEnd);

                    if (!hasOverlap)
                    {
                        slots.Add(new AvailableTimeSlotModel(
                            slotStart,
                            slotEnd,
                            slotStart.ToString("HH:mm"),
                            $"{slotStart:HH:mm} – {slotEnd:HH:mm}"));
                    }
                }
            }

            vetSlotModels.Add(new VeterinarianDailySlotsModel
            {
                VeterinarianId = vet.Id,
                FullName = vet.FullName,
                Title = vet.Title,
                Specialties = specialties,
                IsWorkingOnDate = true,
                WorkingHoursText = $"{effectiveOpen:HH:mm} – {effectiveClose:HH:mm}",
                AvailableSlots = slots
            });
        }

        return ServiceResult<ServiceAvailabilityModel>.Ok(new ServiceAvailabilityModel
        {
            ServiceId = service.Id,
            ServiceName = service.Name,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Date = date,
            Veterinarians = vetSlotModels
        });
    }

    public async Task<AppointmentIndexViewModel> GetIndexAsync(
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        AppointmentStatus? statusFilter,
        DateOnly? dateFilter,
        string? searchTerm,
        CancellationToken ct = default)
    {
        var baseScope = context.Appointments.AsNoTracking();

        if (!isAdmin)
        {
            if (isVeteriner)
            {
                baseScope = baseScope.Where(a => a.Veterinarian.UserId == actorUserId);
            }
            else
            {
                baseScope = baseScope.Where(a => a.Pet.OwnerId == actorUserId);
            }
        }

        var pendingCount = await baseScope.CountAsync(a => a.Status == AppointmentStatus.Bekliyor, ct);
        var approvedCount = await baseScope.CountAsync(a => a.Status == AppointmentStatus.Onaylandi, ct);
        var completedCount = await baseScope.CountAsync(a => a.Status == AppointmentStatus.Tamamlandi, ct);

        var query = baseScope;

        if (statusFilter.HasValue)
        {
            query = query.Where(a => a.Status == statusFilter.Value);
        }

        if (dateFilter.HasValue)
        {
            var dayStart = DateTime.SpecifyKind(dateFilter.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
            var dayEnd = DateTime.SpecifyKind(dateFilter.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
            query = query.Where(a => a.StartDateTime >= dayStart && a.StartDateTime < dayEnd);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(a =>
                a.Pet.Name.ToLower().Contains(term) ||
                a.Service.Name.ToLower().Contains(term) ||
                a.Veterinarian.FullName.ToLower().Contains(term) ||
                a.Pet.Owner.FullName.ToLower().Contains(term));
        }

        var items = await query
            .OrderByDescending(a => a.StartDateTime)
            .Select(a => new AppointmentListItemViewModel
            {
                Id = a.Id,
                PetId = a.PetId,
                PetName = a.Pet.Name,
                PetSpecies = a.Pet.Species,
                OwnerFullName = a.Pet.Owner.FullName,
                VeterinarianId = a.VeterinarianId,
                VeterinarianName = a.Veterinarian.FullName,
                ServiceName = a.Service.Name,
                StartDateTime = a.StartDateTime,
                EndDateTime = a.EndDateTime,
                DurationMinutes = a.DurationMinutes,
                Price = a.Price,
                Status = a.Status,
                HasExaminationNote = a.ExaminationNote != null && a.ExaminationNote != ""
            })
            .ToListAsync(ct);

        return new AppointmentIndexViewModel
        {
            StatusFilter = statusFilter,
            DateFilter = dateFilter,
            SearchTerm = searchTerm,
            IsAdmin = isAdmin,
            IsVeteriner = isVeteriner && !isAdmin,
            IsOwner = !isAdmin && !isVeteriner,
            PendingCount = pendingCount,
            ApprovedCount = approvedCount,
            CompletedCount = completedCount,
            Appointments = items
        };
    }

    public async Task<ServiceResult<Appointment>> GetDetailsAsync(
        int id,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        var appt = await context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
                .ThenInclude(p => p.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (appt is null)
        {
            return ServiceResult<Appointment>.NotFound("Randevu kaydı bulunamadı.");
        }

        if (!CanViewAppointment(appt, actorUserId, isAdmin, isVeteriner))
        {
            return ServiceResult<Appointment>.Forbidden("Başka bir kullanıcıya veya hekime ait randevu kaydını görüntüleyemezsiniz.");
        }

        return ServiceResult<Appointment>.Ok(appt);
    }

    public async Task PopulateBookingOptionsAsync(
        AppointmentBookingViewModel model,
        string actorUserId,
        bool isAdmin,
        int? excludeAppointmentId = null,
        CancellationToken ct = default)
    {
        var petsQuery = context.Pets.AsNoTracking();
        if (!isAdmin)
        {
            petsQuery = petsQuery.Where(p => p.OwnerId == actorUserId);
        }

        model.AvailablePets = await petsQuery
            .OrderBy(p => p.Name)
            .Select(p => new SelectionOptionViewModel
            {
                Id = p.Id,
                Label = isAdmin ? $"{p.Name} ({p.Species} — {p.Owner.FullName})" : $"{p.Name} ({p.Species})",
                SubLabel = p.Breed
            })
            .ToListAsync(ct);

        model.AvailableServices = await context.Services
            .AsNoTracking()
            .Where(s => s.IsActive || s.Id == model.ServiceId)
            .OrderBy(s => s.Name)
            .Select(s => new SelectionOptionViewModel
            {
                Id = s.Id,
                Label = s.Name,
                SubLabel = $"{s.DurationMinutes} dk — {s.Price:N2} ₺"
            })
            .ToListAsync(ct);

        var vetsQuery = context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive || v.Id == model.VeterinarianId);

        if (model.ServiceId > 0)
        {
            vetsQuery = vetsQuery.Where(v =>
                v.Id == model.VeterinarianId ||
                v.VeterinarianServices.Any(vs => vs.ServiceId == model.ServiceId));
        }

        model.AvailableVeterinarians = await vetsQuery
            .OrderBy(v => v.FullName)
            .Select(v => new SelectionOptionViewModel
            {
                Id = v.Id,
                Label = v.FullName,
                SubLabel = v.Title
            })
            .ToListAsync(ct);

        if (model.ServiceId == 0 && model.AvailableServices.Count > 0)
        {
            model.ServiceId = model.AvailableServices[0].Id;
        }

        if (model.PetId == 0 && model.AvailablePets.Count > 0)
        {
            model.PetId = model.AvailablePets[0].Id;
        }

        if (model.ServiceId > 0 && model.AppointmentDate >= DateOnly.FromDateTime(DateTime.Today))
        {
            var slotResult = await GetAvailableSlotsAsync(model.ServiceId, model.AppointmentDate, excludeAppointmentId, ct);
            if (slotResult.IsSuccess)
            {
                model.SlotPreview = slotResult.Data;
            }
        }
    }

    public async Task<ServiceResult<int>> CreateAsync(
        AppointmentBookingViewModel model,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var validation = await ValidateBookingRulesAsync(model, actorUserId, isAdmin, excludeAppointmentId: null, ct);
        if (!validation.IsSuccess)
        {
            return ServiceResult<int>.Fail(validation.ErrorMessage!, validation.ErrorType);
        }

        var (service, start, end) = validation.Data!;

        var appointment = new Appointment
        {
            PetId = model.PetId,
            VeterinarianId = model.VeterinarianId,
            ServiceId = service.Id,
            StartDateTime = start,
            EndDateTime = end,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Bekliyor,
            OwnerNotes = model.OwnerNotes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        context.Appointments.Add(appointment);
        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return ServiceResult<int>.Ok(appointment.Id);
    }

    public async Task<ServiceResult<AppointmentBookingViewModel>> GetEditFormAsync(
        int id,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        var appt = await context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (appt is null)
        {
            return ServiceResult<AppointmentBookingViewModel>.NotFound("Randevu kaydı bulunamadı.");
        }

        if (!isAdmin && appt.Pet.OwnerId != actorUserId)
        {
            return ServiceResult<AppointmentBookingViewModel>.Forbidden("Başka bir üyeye ait randevuyu düzenleyemezsiniz.");
        }

        if (!isAdmin && appt.Status != AppointmentStatus.Bekliyor)
        {
            return ServiceResult<AppointmentBookingViewModel>.Fail(
                "Yalnızca 'Bekliyor' durumundaki randevuların tarih ve saati güncellenebilir.");
        }

        if (isAdmin && appt.Status is not (AppointmentStatus.Bekliyor or AppointmentStatus.Onaylandi))
        {
            return ServiceResult<AppointmentBookingViewModel>.Fail(
                "Tamamlanmış, reddedilmiş veya iptal edilmiş randevular yeniden planlanamaz.");
        }

        var form = new AppointmentBookingViewModel
        {
            Id = appt.Id,
            PetId = appt.PetId,
            ServiceId = appt.ServiceId,
            VeterinarianId = appt.VeterinarianId,
            AppointmentDate = DateOnly.FromDateTime(appt.StartDateTime),
            StartTime = TimeOnly.FromDateTime(appt.StartDateTime),
            OwnerNotes = appt.OwnerNotes
        };

        await PopulateBookingOptionsAsync(form, actorUserId, isAdmin, excludeAppointmentId: id, ct);
        return ServiceResult<AppointmentBookingViewModel>.Ok(form);
    }

    public async Task<ServiceResult> RescheduleAsync(
        int id,
        AppointmentBookingViewModel model,
        string actorUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        var appt = await context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (appt is null)
        {
            return ServiceResult.NotFound("Güncellenmek istenen randevu kaydı bulunamadı.");
        }

        if (!isAdmin && appt.Pet.OwnerId != actorUserId)
        {
            return ServiceResult.Forbidden("Başka bir üyeye ait randevuyu düzenleyemezsiniz.");
        }

        if (!isAdmin && appt.Status != AppointmentStatus.Bekliyor)
        {
            return ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular güncellenebilir.");
        }

        if (isAdmin && appt.Status is not (AppointmentStatus.Bekliyor or AppointmentStatus.Onaylandi))
        {
            return ServiceResult.Fail("Tamamlanmış, reddedilmiş veya iptal edilmiş randevular yeniden planlanamaz.");
        }

        var validation = await ValidateBookingRulesAsync(model, actorUserId, isAdmin, excludeAppointmentId: id, ct);
        if (!validation.IsSuccess)
        {
            return ServiceResult.Fail(validation.ErrorMessage!, validation.ErrorType);
        }

        var (service, start, end) = validation.Data!;

        appt.PetId = model.PetId;
        appt.VeterinarianId = model.VeterinarianId;
        appt.ServiceId = service.Id;
        appt.StartDateTime = start;
        appt.EndDateTime = end;
        appt.DurationMinutes = service.DurationMinutes;
        appt.Price = service.Price;
        appt.OwnerNotes = model.OwnerNotes?.Trim();
        appt.UpdatedAt = DateTime.UtcNow;

        if (!isAdmin)
        {
            appt.Status = AppointmentStatus.Bekliyor;
        }

        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ApproveAsync(
        int id,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        var appt = await context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (appt is null)
        {
            return ServiceResult.NotFound("Randevu kaydı bulunamadı.");
        }

        if (!CanManageClinicalWorkflow(appt, actorUserId, isAdmin, isVeteriner))
        {
            return ServiceResult.Forbidden("Yalnızca randevunun atandığı veteriner hekim veya yönetici onay verebilir.");
        }

        if (appt.Status != AppointmentStatus.Bekliyor)
        {
            return ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.");
        }

        appt.Status = AppointmentStatus.Onaylandi;
        appt.RejectionReason = null;
        appt.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectAsync(
        int id,
        string? reason,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        var appt = await context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (appt is null)
        {
            return ServiceResult.NotFound("Randevu kaydı bulunamadı.");
        }

        if (!CanManageClinicalWorkflow(appt, actorUserId, isAdmin, isVeteriner))
        {
            return ServiceResult.Forbidden("Yalnızca randevunun atandığı veteriner hekim veya yönetici randevuyu reddedebilir.");
        }

        if (appt.Status != AppointmentStatus.Bekliyor)
        {
            return ServiceResult.Fail("Yalnızca 'Bekliyor' durumundaki randevular reddedilebilir.");
        }

        appt.Status = AppointmentStatus.Reddedildi;
        appt.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Hekim / klinik tarafından uygun görülmedi." : reason.Trim();
        appt.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelAsync(
        int id,
        string? reason,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        var appt = await context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (appt is null)
        {
            return ServiceResult.NotFound("Randevu kaydı bulunamadı.");
        }

        var isOwner = appt.Pet.OwnerId == actorUserId;
        var isAssignedVet = isVeteriner && appt.Veterinarian.UserId == actorUserId;

        if (!isAdmin && !isOwner && !isAssignedVet)
        {
            return ServiceResult.Forbidden("Başka bir kullanıcıya ait randevuyu iptal etme yetkiniz yoktur.");
        }

        if (appt.Status is not (AppointmentStatus.Bekliyor or AppointmentStatus.Onaylandi))
        {
            return ServiceResult.Fail("Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");
        }

        appt.Status = AppointmentStatus.IptalEdildi;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            appt.RejectionReason = reason.Trim();
        }

        appt.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(ct);

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CompleteAsync(
        int id,
        string? examinationNote,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        var appt = await context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (appt is null)
        {
            return ServiceResult.NotFound("Randevu kaydı bulunamadı.");
        }

        if (!CanManageClinicalWorkflow(appt, actorUserId, isAdmin, isVeteriner))
        {
            return ServiceResult.Forbidden("Yalnızca randevunun atandığı veteriner hekim veya yönetici muayeneyi tamamlayabilir.");
        }

        if (appt.Status != AppointmentStatus.Onaylandi)
        {
            return ServiceResult.Fail("Yalnızca 'Onaylandı' durumundaki randevular tamamlandı olarak işaretlenebilir.");
        }

        appt.Status = AppointmentStatus.Tamamlandi;
        if (!string.IsNullOrWhiteSpace(examinationNote))
        {
            appt.ExaminationNote = examinationNote.Trim();
        }

        appt.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(ct);

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SaveExaminationNoteAsync(
        int id,
        string examinationNote,
        string actorUserId,
        bool isAdmin,
        bool isVeteriner,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(examinationNote) || examinationNote.Trim().Length < 3)
        {
            return ServiceResult.Fail("Muayene notu en az 3 karakter olmalıdır.");
        }

        var appt = await context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (appt is null)
        {
            return ServiceResult.NotFound("Randevu kaydı bulunamadı.");
        }

        if (!CanManageClinicalWorkflow(appt, actorUserId, isAdmin, isVeteriner))
        {
            return ServiceResult.Forbidden("Başka bir veteriner hekime ait randevu için muayene notu giremezsiniz.");
        }

        if (appt.Status != AppointmentStatus.Tamamlandi)
        {
            return ServiceResult.Fail("Muayene notu yalnızca 'Tamamlandı' durumundaki randevular için girilebilir.");
        }

        appt.ExaminationNote = examinationNote.Trim();
        appt.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var appt = await context.Appointments.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appt is null)
        {
            return ServiceResult.NotFound("Silinmek istenen randevu kaydı bulunamadı.");
        }

        context.Appointments.Remove(appt);
        await context.SaveChangesAsync(ct);
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult<(Service Service, DateTime Start, DateTime End)>> ValidateBookingRulesAsync(
        AppointmentBookingViewModel model,
        string actorUserId,
        bool isAdmin,
        int? excludeAppointmentId,
        CancellationToken ct)
    {
        // 1. Evcil hayvan varlığı ve sahiplik (Anti-IDOR) kontrolü
        var pet = await context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == model.PetId, ct);

        if (pet is null)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.NotFound("Seçilen evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != actorUserId)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Forbidden(
                "Başka bir üyeye ait evcil hayvan için randevu oluşturamazsınız.");
        }

        // 2. Tarih ve saat kontrolü (Geçmişe randevu yasağı)
        var rawStart = model.CombinedStartDateTime;
        var start = new DateTime(rawStart.Year, rawStart.Month, rawStart.Day, rawStart.Hour, rawStart.Minute, 0, DateTimeKind.Unspecified);

        if (start <= DateTime.Now)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail("Geçmiş bir tarih veya saat için randevu oluşturulamaz.");
        }

        // 3. Hizmet ve hekim yetkinlik kontrolü
        var service = await context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == model.ServiceId && s.IsActive, ct);

        if (service is null)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail("Seçilen hizmet bulunamadı veya şu anda aktif değil.");
        }

        var vet = await context.Veterinarians
            .AsNoTracking()
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == model.VeterinarianId && v.IsActive, ct);

        if (vet is null)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail("Seçilen veteriner hekim bulunamadı veya aktif değil.");
        }

        if (!vet.VeterinarianServices.Any(vs => vs.ServiceId == service.Id))
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                $"'{vet.FullName}', seçilen '{service.Name}' hizmetini vermemektedir. Lütfen bu hizmeti veren bir hekim seçiniz.");
        }

        // 4. Klinik ve hekim çalışma saatleri (hizmet süresiyle birlikte) kontrolü
        var end = start.AddMinutes(service.DurationMinutes);
        if (end.Date != start.Date)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail("Randevu bitiş saati aynı gün içinde olmalıdır.");
        }

        var daySchedule = vet.Availabilities.FirstOrDefault(a => a.DayOfWeek == start.DayOfWeek);
        if (daySchedule is null || !daySchedule.IsWorkingDay)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                $"'{vet.FullName}', {start.DayOfWeek.ToTurkishName()} günleri görev yapmamaktadır.");
        }

        var clinic = await clinicSettingsService.GetSettingsAsync(ct);
        var clinicOpen = clinic?.OpeningTime ?? new TimeOnly(9, 0);
        var clinicClose = clinic?.ClosingTime ?? new TimeOnly(18, 0);

        var effectiveOpen = daySchedule.StartTime > clinicOpen ? daySchedule.StartTime : clinicOpen;
        var effectiveClose = daySchedule.EndTime < clinicClose ? daySchedule.EndTime : clinicClose;

        var startTimeOnly = TimeOnly.FromDateTime(start);
        var endTimeOnly = TimeOnly.FromDateTime(end);

        if (startTimeOnly < effectiveOpen || endTimeOnly > effectiveClose)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                $"Seçilen '{service.Name}' hizmeti {service.DurationMinutes} dakika sürmektedir ({start:HH:mm}–{end:HH:mm}) ve " +
                $"hekimin o günkü müsait çalışma saatleri ({effectiveOpen:HH:mm}–{effectiveClose:HH:mm}) dışına taşmaktadır.");
        }

        // 5. Çakışma (Time Overlap: S1 < E2 && S2 < E1) kontrolü — Hekim ve Evcil Hayvan için
        var overlapQuery = context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.Status != AppointmentStatus.Reddedildi &&
                a.Status != AppointmentStatus.IptalEdildi &&
                start < a.EndDateTime &&
                a.StartDateTime < end);

        if (excludeAppointmentId.HasValue)
        {
            overlapQuery = overlapQuery.Where(a => a.Id != excludeAppointmentId.Value);
        }

        var vetConflict = await overlapQuery
            .Where(a => a.VeterinarianId == vet.Id)
            .Select(a => new { a.StartDateTime, a.EndDateTime })
            .FirstOrDefaultAsync(ct);

        if (vetConflict is not null)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                $"'{vet.FullName}' hekiminin {vetConflict.StartDateTime:dd.MM.yyyy HH:mm}–{vetConflict.EndDateTime:HH:mm} saatleri arasında başka bir randevusu bulunmaktadır.");
        }

        var petConflict = await overlapQuery
            .Where(a => a.PetId == pet.Id)
            .Select(a => new { a.StartDateTime, a.EndDateTime })
            .FirstOrDefaultAsync(ct);

        if (petConflict is not null)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                $"'{pet.Name}' için {petConflict.StartDateTime:dd.MM.yyyy HH:mm}–{petConflict.EndDateTime:HH:mm} saatleri arasında zaten başka bir aktif randevu bulunmaktadır.");
        }

        return ServiceResult<(Service, DateTime, DateTime)>.Ok((service, start, end));
    }

    private static bool CanViewAppointment(Appointment appt, string actorUserId, bool isAdmin, bool isVeteriner)
    {
        if (isAdmin)
        {
            return true;
        }

        if (isVeteriner)
        {
            return appt.Veterinarian.UserId == actorUserId;
        }

        return appt.Pet.OwnerId == actorUserId;
    }

    private static bool CanManageClinicalWorkflow(Appointment appt, string actorUserId, bool isAdmin, bool isVeteriner)
    {
        if (isAdmin)
        {
            return true;
        }

        return isVeteriner && appt.Veterinarian.UserId == actorUserId;
    }
}

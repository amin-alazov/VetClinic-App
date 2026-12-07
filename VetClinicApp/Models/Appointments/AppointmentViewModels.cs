using System.ComponentModel.DataAnnotations;
using VetClinicApp.Entities.Enums;
using VetClinicApp.Models.Veterinarians;

namespace VetClinicApp.Models.Appointments;

public sealed record AvailableTimeSlotModel(
    DateTime StartDateTime,
    DateTime EndDateTime,
    string StartTimeText,
    string RangeText);

public sealed class VeterinarianDailySlotsModel
{
    public int VeterinarianId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string? Title { get; init; }
    public IReadOnlyList<string> Specialties { get; init; } = [];
    public bool IsWorkingOnDate { get; init; }
    public string WorkingHoursText { get; init; } = string.Empty;
    public IReadOnlyList<AvailableTimeSlotModel> AvailableSlots { get; init; } = [];
}

public sealed class ServiceAvailabilityModel
{
    public int ServiceId { get; init; }
    public string ServiceName { get; init; } = string.Empty;
    public int DurationMinutes { get; init; }
    public decimal Price { get; init; }
    public DateOnly Date { get; init; }
    public IReadOnlyList<VeterinarianDailySlotsModel> Veterinarians { get; init; } = [];
}

public class AppointmentBookingViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir klinik hizmet seçiniz.")]
    [Display(Name = "Klinik Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new(10, 0);

    [StringLength(500, ErrorMessage = "Şikayet / not en fazla 500 karakter olabilir.")]
    [Display(Name = "Şikayet / Randevu Notu (Opsiyonel)")]
    public string? OwnerNotes { get; set; }

    public IReadOnlyList<SelectionOptionViewModel> AvailablePets { get; set; } = [];
    public IReadOnlyList<SelectionOptionViewModel> AvailableServices { get; set; } = [];
    public IReadOnlyList<SelectionOptionViewModel> AvailableVeterinarians { get; set; } = [];
    public ServiceAvailabilityModel? SlotPreview { get; set; }

    public DateTime CombinedStartDateTime =>
        DateTime.SpecifyKind(AppointmentDate.ToDateTime(StartTime), DateTimeKind.Unspecified);
}

public class ExaminationNoteFormViewModel
{
    public int AppointmentId { get; set; }

    [Required(ErrorMessage = "Muayene notu boş bırakılamaz.")]
    [StringLength(2000, MinimumLength = 3, ErrorMessage = "Muayene notu 3 ile 2000 karakter arasında olmalıdır.")]
    [Display(Name = "Hekim Muayene ve Tedavi Notu")]
    public string ExaminationNote { get; set; } = string.Empty;
}

public class AppointmentListItemViewModel
{
    public int Id { get; init; }
    public int PetId { get; init; }
    public string PetName { get; init; } = string.Empty;
    public string PetSpecies { get; init; } = string.Empty;
    public string OwnerFullName { get; init; } = string.Empty;
    public int VeterinarianId { get; init; }
    public string VeterinarianName { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;
    public DateTime StartDateTime { get; init; }
    public DateTime EndDateTime { get; init; }
    public int DurationMinutes { get; init; }
    public decimal Price { get; init; }
    public AppointmentStatus Status { get; init; }
    public bool HasExaminationNote { get; init; }
}

public class AppointmentIndexViewModel
{
    public AppointmentStatus? StatusFilter { get; init; }
    public DateOnly? DateFilter { get; init; }
    public string? SearchTerm { get; init; }
    public bool IsAdmin { get; init; }
    public bool IsVeteriner { get; init; }
    public bool IsOwner { get; init; }
    public int PendingCount { get; init; }
    public int ApprovedCount { get; init; }
    public int CompletedCount { get; init; }
    public IReadOnlyList<AppointmentListItemViewModel> Appointments { get; init; } = [];
}

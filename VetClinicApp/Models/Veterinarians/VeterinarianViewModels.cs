using System.ComponentModel.DataAnnotations;
using VetClinicApp.Constants;

namespace VetClinicApp.Models.Veterinarians;

public class SelectionOptionViewModel
{
    public int Id { get; init; }
    public string Label { get; init; } = string.Empty;
    public string? SubLabel { get; init; }
}

public class ScheduleDayInputModel
{
    public DayOfWeek DayOfWeek { get; set; }

    public string DayName => DayOfWeek.ToTurkishName();

    public bool IsWorkingDay { get; set; }

    [DataType(DataType.Time)]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [DataType(DataType.Time)]
    public TimeOnly EndTime { get; set; } = new(17, 0);
}

public abstract class VeterinarianFormBaseViewModel
{
    [Required(ErrorMessage = "Hekim Ad Soyad alanı zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad Soyad 3 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(80, ErrorMessage = "Unvan en fazla 80 karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string? Title { get; set; } = "Veteriner Hekim";

    [Required(ErrorMessage = "Giriş e-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(150, ErrorMessage = "E-posta en fazla 150 karakter olabilir.")]
    [Display(Name = "E-Posta Adresi (Sisteme Giriş)")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(30, ErrorMessage = "Telefon en fazla 30 karakter olabilir.")]
    [Display(Name = "Telefon Numarası")]
    public string? Phone { get; set; }

    [StringLength(1000, ErrorMessage = "Özgeçmiş en fazla 1000 karakter olabilir.")]
    [Display(Name = "Özgeçmiş / Biyografi")]
    public string? Biography { get; set; }

    [Display(Name = "Profil Fotoğrafı (JPG, PNG, WEBP — Maks. 2 MB)")]
    public IFormFile? PhotoFile { get; set; }

    public string? ExistingPhotoUrl { get; set; }

    [Display(Name = "Aktif Hekim (Randevuya Açık)")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SelectedSpecialtyIds { get; set; } = [];

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = [];

    public List<ScheduleDayInputModel> Schedule { get; set; } = BuildDefaultSchedule();

    public IReadOnlyList<SelectionOptionViewModel> AvailableSpecialties { get; set; } = [];

    public IReadOnlyList<SelectionOptionViewModel> AvailableServices { get; set; } = [];

    public TimeOnly ClinicOpeningTime { get; set; } = new(9, 0);

    public TimeOnly ClinicClosingTime { get; set; } = new(18, 0);

    public static List<ScheduleDayInputModel> BuildDefaultSchedule()
    {
        return DayOfWeekExtensions.OrderedWeekDays
            .Select(day => new ScheduleDayInputModel
            {
                DayOfWeek = day,
                IsWorkingDay = day is not DayOfWeek.Sunday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0)
            })
            .ToList();
    }
}

public class VeterinarianCreateViewModel : VeterinarianFormBaseViewModel
{
    [Required(ErrorMessage = "Hekim giriş şifresi zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş Şifresi")]
    public string Password { get; set; } = string.Empty;
}

public class VeterinarianEditViewModel : VeterinarianFormBaseViewModel
{
    public int Id { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Yeni şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni Şifre (Değiştirmek istemiyorsanız boş bırakın)")]
    public string? NewPassword { get; set; }
}

public class VeterinarianCardViewModel
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string? Title { get; init; }
    public string Email { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string? Biography { get; init; }
    public string? PhotoUrl { get; init; }
    public bool IsActive { get; init; }
    public IReadOnlyList<string> Specialties { get; init; } = [];
    public IReadOnlyList<string> Services { get; init; } = [];
    public int WorkingDaysCount { get; init; }
    public int AppointmentCount { get; init; }
}

public class VeterinarianCatalogViewModel
{
    public int? SpecialtyId { get; init; }
    public int? ServiceId { get; init; }
    public bool IncludeInactive { get; init; }
    public IReadOnlyList<SelectionOptionViewModel> Specialties { get; init; } = [];
    public IReadOnlyList<SelectionOptionViewModel> Services { get; init; } = [];
    public IReadOnlyList<VeterinarianCardViewModel> Veterinarians { get; init; } = [];
}

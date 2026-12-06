using System.ComponentModel.DataAnnotations;
using VetClinicApp.Models.Veterinarians;

namespace VetClinicApp.Models.Vaccinations;

public class VaccinationFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan (Hasta)")]
    public int PetId { get; set; }

    [Display(Name = "Uygulayan Veteriner Hekim")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşının yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly AdministeredDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    [Display(Name = "Bir Sonraki Doz Tarihi (Opsiyonel)")]
    public DateOnly? NextDoseDate { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Klinik Notları / Doz Bilgisi")]
    public string? Notes { get; set; }

    public IReadOnlyList<SelectionOptionViewModel> AvailablePets { get; set; } = [];

    public IReadOnlyList<SelectionOptionViewModel> AvailableVeterinarians { get; set; } = [];
}

public class VaccinationListItemViewModel
{
    public int Id { get; init; }
    public int PetId { get; init; }
    public string PetName { get; init; } = string.Empty;
    public string PetSpecies { get; init; } = string.Empty;
    public string OwnerFullName { get; init; } = string.Empty;
    public string VaccineName { get; init; } = string.Empty;
    public DateOnly AdministeredDate { get; init; }
    public DateOnly? NextDoseDate { get; init; }
    public string? VeterinarianName { get; init; }
    public string? Notes { get; init; }
}

public class VaccinationIndexViewModel
{
    public int? SelectedPetId { get; init; }
    public bool UpcomingOnly { get; init; }
    public string? SearchTerm { get; init; }
    public bool CanManage { get; init; }
    public int TotalCount { get; init; }
    public int DueWithin30DaysCount { get; init; }
    public int OverdueCount { get; init; }
    public IReadOnlyList<SelectionOptionViewModel> FilterablePets { get; init; } = [];
    public IReadOnlyList<VaccinationListItemViewModel> Records { get; init; } = [];
}

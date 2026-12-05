using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Models.Pets;

public class OwnerOptionViewModel
{
    public string UserId { get; init; } = string.Empty;
    public string DisplayText { get; init; } = string.Empty;
}

public class PetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Ad 2 ile 80 karakter arasında olmalıdır.")]
    [Display(Name = "Evcil Hayvan Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçimi zorunludur (örn. Kedi, Köpek).")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = "Kedi";

    [StringLength(80, ErrorMessage = "Irk / cins en fazla 80 karakter olabilir.")]
    [Display(Name = "Irk / Cins")]
    public string? Breed { get; set; }

    [StringLength(20, ErrorMessage = "Cinsiyet en fazla 20 karakter olabilir.")]
    [Display(Name = "Cinsiyet")]
    public string? Gender { get; set; } = "Dişi";

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Range(typeof(decimal), "0.01", "500", ErrorMessage = "Ağırlık 0.01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Ağırlık (kg)")]
    public decimal? WeightKg { get; set; }

    [StringLength(50, ErrorMessage = "Mikroçip numarası en fazla 50 karakter olabilir.")]
    [Display(Name = "Mikroçip Numarası")]
    public string? MicrochipNumber { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Genel Sağlık Notları / Alerjiler")]
    public string? Notes { get; set; }

    [Display(Name = "Fotoğraf (JPG, PNG, WEBP — Maks. 2 MB)")]
    public IFormFile? PhotoFile { get; set; }

    public string? ExistingPhotoUrl { get; set; }

    // Yalnızca Admin rolü için kullanılır; Üye rolünde servis katmanı tarafından yoksayılır (Overposting koruması)
    [Display(Name = "Hayvan Sahibi (Üye)")]
    public string? SelectedOwnerId { get; set; }

    public IReadOnlyList<OwnerOptionViewModel> AvailableOwners { get; set; } = [];
}

public class PetListItemViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Species { get; init; } = string.Empty;
    public string? Breed { get; init; }
    public string? Gender { get; init; }
    public DateOnly? BirthDate { get; init; }
    public decimal? WeightKg { get; init; }
    public string? MicrochipNumber { get; init; }
    public string? PhotoUrl { get; init; }
    public string OwnerId { get; init; } = string.Empty;
    public string OwnerFullName { get; init; } = string.Empty;
    public string OwnerEmail { get; init; } = string.Empty;
    public int VaccinationCount { get; init; }
    public DateOnly? NextVaccineDate { get; init; }
    public int AppointmentCount { get; init; }
}

public class PetIndexViewModel
{
    public string? SpeciesFilter { get; init; }
    public string? SearchTerm { get; init; }
    public bool CanManageAll { get; init; }
    public bool IsReadOnlyStaffView { get; init; }
    public IReadOnlyList<string> AvailableSpecies { get; init; } = [];
    public IReadOnlyList<PetListItemViewModel> Pets { get; init; } = [];
}

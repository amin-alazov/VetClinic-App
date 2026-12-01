using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Entities;

public class Veterinarian
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hekim Ad Soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(80, ErrorMessage = "Unvan en fazla 80 karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string? Title { get; set; } = "Veteriner Hekim";

    [StringLength(1000, ErrorMessage = "Özgeçmiş en fazla 1000 karakter olabilir.")]
    [Display(Name = "Özgeçmiş / Biyografi")]
    public string? Biography { get; set; }

    [StringLength(30, ErrorMessage = "Telefon en fazla 30 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [StringLength(300)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoUrl { get; set; }

    [Display(Name = "Aktif Mi?")]
    public bool IsActive { get; set; } = true;

    public ApplicationUser User { get; set; } = null!;

    public ICollection<VeterinarianSpecialty> VeterinarianSpecialties { get; set; } = new List<VeterinarianSpecialty>();

    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public ICollection<VaccinationRecord> RecordedVaccinations { get; set; } = new List<VaccinationRecord>();
}

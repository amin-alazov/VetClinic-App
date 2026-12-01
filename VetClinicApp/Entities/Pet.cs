using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Entities;

public class Pet
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Evcil hayvan adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür alanı zorunludur (örn. Kedi, Köpek).")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    [Display(Name = "Irk / Cins")]
    public string? Breed { get; set; }

    [StringLength(20, ErrorMessage = "Cinsiyet en fazla 20 karakter olabilir.")]
    [Display(Name = "Cinsiyet")]
    public string? Gender { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Range(typeof(decimal), "0.01", "500", ErrorMessage = "Ağırlık 0.01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Ağırlık (kg)")]
    public decimal? WeightKg { get; set; }

    [StringLength(50, ErrorMessage = "Mikroçip numarası en fazla 50 karakter olabilir.")]
    [Display(Name = "Mikroçip Numarası")]
    public string? MicrochipNumber { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Genel Notlar / Alerjiler")]
    public string? Notes { get; set; }

    [StringLength(300)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoUrl { get; set; }

    [Display(Name = "Kayıt Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser Owner { get; set; } = null!;

    public ICollection<VaccinationRecord> VaccinationRecords { get; set; } = new List<VaccinationRecord>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

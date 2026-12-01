using System.ComponentModel.DataAnnotations;
using VetClinicApp.Entities.Enums;

namespace VetClinicApp.Entities;

public class Appointment
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Randevu başlangıç zamanı zorunludur.")]
    [Display(Name = "Başlangıç Zamanı")]
    public DateTime StartDateTime { get; set; }

    [Required]
    [Display(Name = "Bitiş Zamanı")]
    public DateTime EndDateTime { get; set; }

    [Range(10, 480)]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; }

    [Range(typeof(decimal), "0", "100000")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

    [StringLength(500, ErrorMessage = "Şikayet / açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Randevu Notu / Şikayet")]
    public string? OwnerNotes { get; set; }

    [StringLength(500, ErrorMessage = "Ret / iptal nedeni en fazla 500 karakter olabilir.")]
    [Display(Name = "Ret / İptal Nedeni")]
    public string? RejectionReason { get; set; }

    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? ExaminationNote { get; set; }

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Güncellenme Tarihi")]
    public DateTime? UpdatedAt { get; set; }

    public Pet Pet { get; set; } = null!;

    public Veterinarian Veterinarian { get; set; } = null!;

    public Service Service { get; set; } = null!;
}

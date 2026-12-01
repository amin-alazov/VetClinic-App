using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Entities;

public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(120, ErrorMessage = "Hizmet adı en fazla 120 karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Range(10, 480, ErrorMessage = "Hizmet süresi 10 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; } = 30;

    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Ücret 0 ile 100.000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Price { get; set; }

    [Display(Name = "Aktif Mi?")]
    public bool IsActive { get; set; } = true;

    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

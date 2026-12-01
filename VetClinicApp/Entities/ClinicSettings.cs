using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Entities;

public class ClinicSettings
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Klinik adı en fazla 150 karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Name { get; set; } = "Sakarya Veteriner Kliniği";

    [Required(ErrorMessage = "Adres alanı zorunludur.")]
    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(30, ErrorMessage = "Telefon numarası en fazla 30 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(100)]
    [Display(Name = "E-Posta")]
    public string? Email { get; set; }

    [StringLength(1000)]
    [Display(Name = "Hakkımızda / Açıklama")]
    public string? Description { get; set; }

    [Required]
    [Display(Name = "Açılış Saati")]
    public TimeOnly OpeningTime { get; set; } = new(9, 0);

    [Required]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly ClosingTime { get; set; } = new(18, 0);

    [Range(10, 120, ErrorMessage = "Randevu zaman aralığı 10 ile 120 dakika arasında olmalıdır.")]
    [Display(Name = "Varsayılan Slot Aralığı (Dk)")]
    public int SlotIntervalMinutes { get; set; } = 30;
}

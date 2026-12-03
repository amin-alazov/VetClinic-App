using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Models.Admin;

public class SpecialtyFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Uzmanlık alanı adı 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Uzmanlık Alanı Adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Açıklama en fazla 300 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }
}

public class SpecialtyListItemViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int VeterinarianCount { get; init; }
}

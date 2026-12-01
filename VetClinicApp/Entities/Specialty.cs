using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Entities;

public class Specialty
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Uzmanlık alanı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Açıklama en fazla 300 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    public ICollection<VeterinarianSpecialty> VeterinarianSpecialties { get; set; } = new List<VeterinarianSpecialty>();
}

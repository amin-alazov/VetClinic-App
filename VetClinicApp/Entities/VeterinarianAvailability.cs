using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.Entities;

public class VeterinarianAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }

    public Veterinarian Veterinarian { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; } = new(17, 0);

    [Display(Name = "Çalışma Günü Mü?")]
    public bool IsWorkingDay { get; set; } = true;
}

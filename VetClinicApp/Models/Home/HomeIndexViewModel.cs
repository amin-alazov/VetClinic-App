using VetClinicApp.Entities;

namespace VetClinicApp.Models.Home;

public class HomeIndexViewModel
{
    public ClinicSettings? Clinic { get; set; }

    public IReadOnlyList<Service> Services { get; set; } = [];

    public IReadOnlyList<Veterinarian> Veterinarians { get; set; } = [];
}

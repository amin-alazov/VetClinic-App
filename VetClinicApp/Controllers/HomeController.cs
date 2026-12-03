using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Data;
using VetClinicApp.Models;
using VetClinicApp.Models.Home;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers;

public class HomeController(
    IClinicSettingsService clinicSettingsService,
    IServiceCatalogService serviceCatalogService,
    ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var clinic = await clinicSettingsService.GetSettingsAsync(ct);
        var services = await serviceCatalogService.GetActiveServicesAsync(ct);

        var veterinarians = await context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive)
            .Include(v => v.VeterinarianSpecialties)
                .ThenInclude(vs => vs.Specialty)
            .OrderBy(v => v.FullName)
            .ToListAsync(ct);

        var viewModel = new HomeIndexViewModel
        {
            Clinic = clinic,
            Services = services,
            Veterinarians = veterinarians
        };

        return View(viewModel);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

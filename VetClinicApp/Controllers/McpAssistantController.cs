using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.DTOs;
using VetClinicApp.Entities;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers;

[Authorize]
public class McpAssistantController(
    UserManager<ApplicationUser> userManager,
    IJwtTokenService jwtTokenService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Challenge();
        }

        TokenResponseDto tokenDto = await jwtTokenService.CreateTokenForUserAsync(user);
        return View(tokenDto);
    }
}

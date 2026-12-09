using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinicApp.DTOs;
using VetClinicApp.Entities;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Controllers.Api;

[ApiController]
[Route("api/auth")]
public sealed class AuthApiController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IJwtTokenService jwtTokenService) : ControllerBase
{
    [HttpPost("token")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponseDto>> IssueToken([FromBody] TokenLoginRequestDto request)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Kimlik Doğrulama Başarısız",
                Detail = "E-posta adresi veya şifre hatalı.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var check = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: false);
        if (!check.Succeeded)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Kimlik Doğrulama Başarısız",
                Detail = "E-posta adresi veya şifre hatalı.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var tokenDto = await jwtTokenService.CreateTokenForUserAsync(user);
        return Ok(tokenDto);
    }

    [HttpPost("session-token")]
    [Authorize]
    public async Task<ActionResult<TokenResponseDto>> IssueSessionToken()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Unauthorized();
        }

        var tokenDto = await jwtTokenService.CreateTokenForUserAsync(user);
        return Ok(tokenDto);
    }
}

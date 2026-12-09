using VetClinicApp.DTOs;
using VetClinicApp.Entities;

namespace VetClinicApp.Services.Interfaces;

public interface IJwtTokenService
{
    Task<TokenResponseDto> CreateTokenForUserAsync(ApplicationUser user);
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using VetClinicApp.DTOs;
using VetClinicApp.Entities;
using VetClinicApp.Services.Common;
using VetClinicApp.Services.Interfaces;

namespace VetClinicApp.Services.Implementations;

public sealed class JwtTokenService(
    UserManager<ApplicationUser> userManager,
    JwtSigningKeyProvider keyProvider) : IJwtTokenService
{
    public async Task<TokenResponseDto> CreateTokenForUserAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var nowUtc = DateTime.UtcNow;
        var expiresUtc = nowUtc.AddHours(keyProvider.ExpiryHours);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var credentials = new SigningCredentials(keyProvider.SigningKey, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: keyProvider.Issuer,
            audience: keyProvider.Audience,
            claims: claims,
            notBefore: nowUtc,
            expires: expiresUtc,
            signingCredentials: credentials);

        var encodedToken = new JwtSecurityTokenHandler().WriteToken(jwt);

        return new TokenResponseDto(
            encodedToken,
            "Bearer",
            expiresUtc,
            user.Email ?? string.Empty,
            user.FullName,
            roles.ToList());
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Domain.Entities;
using Domain.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Services;

public class JwtTokenService : ITokenService
{
    private readonly string _secret;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _accessExpirationMinutes;
    public int RefreshExpirationDays { get; }

    public JwtTokenService(IConfiguration configuration)
    {
        _secret = configuration["JWT_SECRET"]
            ?? Environment.GetEnvironmentVariable("JWT_SECRET")
            ?? configuration["Jwt:Secret"]
            ?? "preciffica-dev-jwt-secret-key-change-in-production-32chars!";

        _issuer = configuration["JWT_ISSUER"]
            ?? Environment.GetEnvironmentVariable("JWT_ISSUER")
            ?? configuration["Jwt:Issuer"]
            ?? "preciffica-api";

        _audience = configuration["JWT_AUDIENCE"]
            ?? Environment.GetEnvironmentVariable("JWT_AUDIENCE")
            ?? configuration["Jwt:Audience"]
            ?? "preciffica-front";

        var accessMinStr = configuration["JWT_ACCESS_EXPIRATION_MINUTES"]
            ?? Environment.GetEnvironmentVariable("JWT_ACCESS_EXPIRATION_MINUTES")
            ?? configuration["Jwt:AccessExpirationMinutes"];
        _accessExpirationMinutes = int.TryParse(accessMinStr, out var min) && min > 0 ? min : 30;

        var refreshDaysStr = configuration["JWT_REFRESH_EXPIRATION_DAYS"]
            ?? Environment.GetEnvironmentVariable("JWT_REFRESH_EXPIRATION_DAYS")
            ?? configuration["Jwt:RefreshExpirationDays"];
        RefreshExpirationDays = int.TryParse(refreshDaysStr, out var days) && days > 0 ? days : 7;
    }

    public TokenGenerationResult GenerateAccessToken(Account account)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_accessExpirationMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
            new(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, account.Username),
            new(JwtRegisteredClaimNames.Email, account.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        var encoded = new JwtSecurityTokenHandler().WriteToken(token);
        return new TokenGenerationResult(encoded, expiresAt);
    }

    public string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public string HashToken(string rawToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}

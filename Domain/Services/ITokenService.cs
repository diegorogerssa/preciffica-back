using Domain.Entities;

namespace Domain.Services;

public record TokenGenerationResult(string AccessToken, DateTime ExpiresAt);

public interface ITokenService
{
    TokenGenerationResult GenerateAccessToken(Account account);
    string GenerateRefreshToken();
    string HashToken(string rawToken);
    int RefreshExpirationDays { get; }
}

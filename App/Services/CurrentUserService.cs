using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Domain.Services;

namespace App.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public bool IsAuthenticated =>
        _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    public int AccountId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var rawId = user?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user?.FindFirstValue(JwtRegisteredClaimNames.Sub);

            if (int.TryParse(rawId, out var id) && id > 0)
            {
                return id;
            }

            throw new UnauthorizedAccessException("Usuário não autenticado.");
        }
    }
}

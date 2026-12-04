using System.Text.RegularExpressions;
using Domain.Entities;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Auth;

public class RegisterRequest
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
}

public class LoginRequest
{
    public string Identifier { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RefreshRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class LogoutRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class AuthUserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? AvatarUrl { get; set; }
}

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public AuthUserDto User { get; set; } = null!;
}

public class AuthService
{
    private readonly DataContext _context;
    private readonly ITokenService _tokenService;
    private readonly PasswordHasher<Account> _passwordHasher = new();

    private static readonly Regex UsernameRegex = new("^[a-z0-9._-]{3,50}$", RegexOptions.Compiled);

    public AuthService(DataContext context, ITokenService tokenService)
    {
        _context = context;
        _tokenService = tokenService;
    }

    public async Task<ResultsData<AuthResponseDto>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var username = (request.Username ?? string.Empty).Trim().ToLowerInvariant();
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var password = request.Password ?? string.Empty;

        if (!UsernameRegex.IsMatch(username))
            return ResultsData<AuthResponseDto>.Error("Usuário inválido. Use 3 a 50 caracteres (letras, números, ponto, hífen ou underline, sem espaços).");

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
            return ResultsData<AuthResponseDto>.Error("Informe um e-mail válido.");

        if (password.Length < 6)
            return ResultsData<AuthResponseDto>.Error("A senha deve ter no mínimo 6 caracteres.");

        var usernameExists = await _context.Accounts.AnyAsync(a => a.Username == username, cancellationToken);
        if (usernameExists)
            return ResultsData<AuthResponseDto>.Error("Este nome de usuário já está em uso.");

        var emailExists = await _context.Accounts.AnyAsync(a => a.Email == email, cancellationToken);
        if (emailExists)
            return ResultsData<AuthResponseDto>.Error("Este e-mail já está cadastrado.");

        var account = new Account
        {
            Username = username,
            Email = email,
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? username : request.DisplayName.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        account.PasswordHash = _passwordHasher.HashPassword(account, password);

        _context.Accounts.Add(account);
        await _context.SaveChangesAsync(cancellationToken);

        // Criar GlobalSettings padrão para o novo usuário
        _context.GlobalSettings.Add(new GlobalSettings
        {
            OwnerId = account.Id,
            DefaultProfitPercentage = 100m,
            CompanyProfitPercentage = 10m,
            SalaryProfitPercentage = 90m,
            AutoRecalculateRecipeCost = false,
            LastUpdated = DateTime.UtcNow
        });

        var authResponse = await IssueSessionTokensAsync(account, cancellationToken);
        return ResultsData<AuthResponseDto>.Success(authResponse);
    }

    public async Task<ResultsData<AuthResponseDto>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var identifier = (request.Identifier ?? string.Empty).Trim().ToLowerInvariant();
        var password = request.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password))
            return ResultsData<AuthResponseDto>.Error("Informe usuário/e-mail e senha.");

        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Username == identifier || a.Email == identifier, cancellationToken);

        if (account == null || !account.IsActive)
            return ResultsData<AuthResponseDto>.Error("Usuário/e-mail ou senha inválidos.");

        if (string.IsNullOrWhiteSpace(account.PasswordHash))
            return ResultsData<AuthResponseDto>.Error("Esta conta utiliza login social. Entre pelo provedor vinculado.");

        var verification = _passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
            return ResultsData<AuthResponseDto>.Error("Usuário/e-mail ou senha inválidos.");

        var authResponse = await IssueSessionTokensAsync(account, cancellationToken);
        return ResultsData<AuthResponseDto>.Success(authResponse);
    }

    public async Task<ResultsData<AuthResponseDto>> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return ResultsData<AuthResponseDto>.Error("Refresh token não informado.");

        var tokenHash = _tokenService.HashToken(request.RefreshToken.Trim());

        var stored = await _context.RefreshTokens
            .Include(rt => rt.Account)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (stored == null || stored.RevokedAt != null || stored.ExpiresAt <= DateTime.UtcNow || !stored.Account.IsActive)
            return ResultsData<AuthResponseDto>.Error("Sessão expirada ou inválida. Faça login novamente.");

        // Token rotation: revoke old token and issue a new pair
        var newRawRefresh = _tokenService.GenerateRefreshToken();
        var newRefreshHash = _tokenService.HashToken(newRawRefresh);

        stored.RevokedAt = DateTime.UtcNow;
        stored.ReplacedByTokenHash = newRefreshHash;

        _context.RefreshTokens.Add(new RefreshToken
        {
            AccountId = stored.AccountId,
            TokenHash = newRefreshHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(_tokenService.RefreshExpirationDays)
        });

        await _context.SaveChangesAsync(cancellationToken);

        var access = _tokenService.GenerateAccessToken(stored.Account);
        return ResultsData<AuthResponseDto>.Success(new AuthResponseDto
        {
            AccessToken = access.AccessToken,
            RefreshToken = newRawRefresh,
            ExpiresAt = access.ExpiresAt,
            User = MapUser(stored.Account)
        });
    }

    public async Task<ResultsData<bool>> LogoutAsync(LogoutRequest request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var tokenHash = _tokenService.HashToken(request.RefreshToken.Trim());
            var stored = await _context.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && rt.RevokedAt == null, cancellationToken);

            if (stored != null)
            {
                stored.RevokedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        return ResultsData<bool>.Success(true);
    }

    public async Task<ResultsData<AuthUserDto>> GetMeAsync(int accountId, CancellationToken cancellationToken)
    {
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == accountId && a.IsActive, cancellationToken);

        if (account == null)
            return ResultsData<AuthUserDto>.Error("Conta não encontrada.");

        return ResultsData<AuthUserDto>.Success(MapUser(account));
    }

    private async Task<AuthResponseDto> IssueSessionTokensAsync(Account account, CancellationToken cancellationToken)
    {
        var access = _tokenService.GenerateAccessToken(account);
        var rawRefresh = _tokenService.GenerateRefreshToken();
        var refreshHash = _tokenService.HashToken(rawRefresh);

        _context.RefreshTokens.Add(new RefreshToken
        {
            AccountId = account.Id,
            TokenHash = refreshHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(_tokenService.RefreshExpirationDays)
        });

        await _context.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto
        {
            AccessToken = access.AccessToken,
            RefreshToken = rawRefresh,
            ExpiresAt = access.ExpiresAt,
            User = MapUser(account)
        };
    }

    private static AuthUserDto MapUser(Account account) => new()
    {
        Id = account.Id,
        Username = account.Username,
        Email = account.Email,
        DisplayName = account.DisplayName,
        AvatarUrl = account.AvatarUrl
    };
}

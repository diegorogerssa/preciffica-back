using System.Text.RegularExpressions;
using Domain.Contracts.Store;
using Domain.Entities;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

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

public class VerifyEmailRequest
{
    public string Token { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class UpdateOnboardingRequest
{
    public bool Completed { get; set; }
}

public class UpdateStoreProfileRequest
{
    public bool CatalogEnabled { get; set; }
    public string? StoreName { get; set; }
    public string? StoreBio { get; set; }
    public string? StoreWhatsApp { get; set; }
    public string? StoreLogoUrl { get; set; }
    public string? StoreLogoPublicId { get; set; }
    public string? StoreBannerTitle { get; set; }
    public string? StoreBannerSubtitle { get; set; }
    public string? StoreBannerImageUrl { get; set; }
    public string? StoreBannerImagePublicId { get; set; }
    public string? StorePromoTitle { get; set; }
    public string? StorePromoSubtitle { get; set; }
    public string? StoreTheme { get; set; }
    public StoreCustomColorsDto? StoreCustomColors { get; set; }
    public string? StoreAllCategoryImageUrl { get; set; }
    public string? StoreAllCategoryImagePublicId { get; set; }
    public string? StoreAllCategoryIconKey { get; set; }
    public string? StoreAnnouncementBar { get; set; }
    public string? StoreBannerMode { get; set; }
    public int? StoreBannerRecipeId { get; set; }
    public bool? ShowBanner { get; set; }
    public bool? ShowFeaturedSection { get; set; }
    public bool? ShowBestSellerBadge { get; set; }
    public bool? ShowWeightAndYield { get; set; }
    public bool? ShowProductQuestionButton { get; set; }
    public string? StoreWhatsAppGreeting { get; set; }
    public List<StoreCheckoutFieldDto>? StoreCheckoutFields { get; set; }
}

public class AuthUserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? AvatarUrl { get; set; }
    public bool EmailVerified { get; set; }
    public bool OnboardingCompleted { get; set; }
    public bool CatalogEnabled { get; set; }
    public string? StoreName { get; set; }
    public string? StoreBio { get; set; }
    public string? StoreWhatsApp { get; set; }
    public string? StoreLogoUrl { get; set; }
    public string? StoreLogoPublicId { get; set; }
    public string? StoreBannerTitle { get; set; }
    public string? StoreBannerSubtitle { get; set; }
    public string? StoreBannerImageUrl { get; set; }
    public string? StoreBannerImagePublicId { get; set; }
    public string? StorePromoTitle { get; set; }
    public string? StorePromoSubtitle { get; set; }
    public string StoreTheme { get; set; } = StorefrontConfigHelper.DefaultTheme;
    public StoreCustomColorsDto? StoreCustomColors { get; set; }
    public string? StoreAllCategoryImageUrl { get; set; }
    public string? StoreAllCategoryImagePublicId { get; set; }
    public string? StoreAllCategoryIconKey { get; set; }
    public string? StoreAnnouncementBar { get; set; }
    public string StoreBannerMode { get; set; } = StorefrontConfigHelper.DefaultBannerMode;
    public int? StoreBannerRecipeId { get; set; }
    public bool ShowBanner { get; set; } = true;
    public bool ShowFeaturedSection { get; set; } = true;
    public bool ShowBestSellerBadge { get; set; } = true;
    public bool ShowWeightAndYield { get; set; } = true;
    public bool ShowProductQuestionButton { get; set; } = false;
    public string? StoreWhatsAppGreeting { get; set; }
    public List<StoreCheckoutFieldDto> StoreCheckoutFields { get; set; } = new();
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
    private readonly IEmailService _emailService;
    private readonly IImageStorageService _imageStorage;
    private readonly IConfiguration _configuration;
    private readonly PasswordHasher<Account> _passwordHasher = new();

    private static readonly Regex UsernameRegex = new("^[a-z0-9._-]{3,50}$", RegexOptions.Compiled);

    public AuthService(
        DataContext context,
        ITokenService tokenService,
        IEmailService emailService,
        IImageStorageService imageStorage,
        IConfiguration configuration)
    {
        _context = context;
        _tokenService = tokenService;
        _emailService = emailService;
        _imageStorage = imageStorage;
        _configuration = configuration;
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
            DefaultYield = 1m,
            DefaultCardFeePercentage = 2m,
            DefaultPlatformFeePercentage = 12m,
            CompanyProfitPercentage = 10m,
            SalaryProfitPercentage = 90m,
            AutoRecalculateRecipeCost = false,
            LastUpdated = DateTime.UtcNow
        });

        var authResponse = await IssueSessionTokensAsync(account, cancellationToken);

        // Enviar e-mail de verificação (Opção A: usuário já entra no app com banner)
        await CreateAndSendVerificationEmailAsync(account, cancellationToken);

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

    public async Task<ResultsData<bool>> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        var rawToken = (request.Token ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(rawToken))
            return ResultsData<bool>.Error("Token de verificação inválido.");

        var hash = _tokenService.HashToken(rawToken);
        var tokenRecord = await _context.AccountTokens
            .Include(t => t.Account)
            .FirstOrDefaultAsync(t =>
                t.TokenHash == hash &&
                t.Type == AccountTokenTypes.EmailVerification,
                cancellationToken);

        if (tokenRecord == null || tokenRecord.UsedAt != null || tokenRecord.ExpiresAt <= DateTime.UtcNow)
            return ResultsData<bool>.Error("Link de verificação inválido ou expirado. Solicite um novo link pelo aplicativo.");

        var now = DateTime.UtcNow;
        tokenRecord.UsedAt = now;
        tokenRecord.Account.EmailVerified = true;
        tokenRecord.Account.EmailVerifiedAt = now;

        await _context.SaveChangesAsync(cancellationToken);
        return new ResultsData<bool>(true, true, "E-mail confirmado com sucesso!");
    }

    public async Task<ResultsData<bool>> ResendVerificationAsync(int accountId, CancellationToken cancellationToken)
    {
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == accountId && a.IsActive, cancellationToken);

        if (account == null)
            return ResultsData<bool>.Error("Conta não encontrada.");

        if (account.EmailVerified)
            return new ResultsData<bool>(true, true, "Seu e-mail já está confirmado.");

        var cutoff = DateTime.UtcNow.AddSeconds(-60);
        var recentlySent = await _context.AccountTokens
            .AnyAsync(t =>
                t.AccountId == account.Id &&
                t.Type == AccountTokenTypes.EmailVerification &&
                t.CreatedAt >= cutoff,
                cancellationToken);

        if (recentlySent)
            return ResultsData<bool>.Error("Aguarde 60 segundos antes de solicitar um novo e-mail de confirmação.");

        await CreateAndSendVerificationEmailAsync(account, cancellationToken);
        return new ResultsData<bool>(true, true, "Enviamos um novo link de confirmação para o seu e-mail.");
    }

    public async Task<ResultsData<bool>> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        const string genericMsg = "Se o e-mail estiver cadastrado, enviaremos um link para redefinir sua senha.";
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
            return new ResultsData<bool>(true, true, genericMsg);

        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Email == email && a.IsActive, cancellationToken);

        if (account == null)
            return new ResultsData<bool>(true, true, genericMsg);

        var cutoff = DateTime.UtcNow.AddSeconds(-60);
        var recentlySent = await _context.AccountTokens
            .AnyAsync(t =>
                t.AccountId == account.Id &&
                t.Type == AccountTokenTypes.PasswordReset &&
                t.CreatedAt >= cutoff,
                cancellationToken);

        if (recentlySent)
            return new ResultsData<bool>(true, true, genericMsg);

        var rawToken = _tokenService.GenerateRefreshToken();
        var hash = _tokenService.HashToken(rawToken);

        var existingUnused = await _context.AccountTokens
            .Where(t => t.AccountId == account.Id && t.Type == AccountTokenTypes.PasswordReset && t.UsedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var old in existingUnused)
        {
            old.UsedAt = DateTime.UtcNow;
        }

        _context.AccountTokens.Add(new AccountToken
        {
            AccountId = account.Id,
            Type = AccountTokenTypes.PasswordReset,
            TokenHash = hash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60)
        });
        await _context.SaveChangesAsync(cancellationToken);

        var resetUrl = $"{GetFrontendBaseUrl()}/reset-password?token={Uri.EscapeDataString(rawToken)}";
        await _emailService.SendPasswordResetAsync(account.Email, account.DisplayName ?? account.Username, resetUrl, cancellationToken);

        return new ResultsData<bool>(true, true, genericMsg);
    }

    public async Task<ResultsData<bool>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var rawToken = (request.Token ?? string.Empty).Trim();
        var newPassword = request.NewPassword ?? string.Empty;

        if (string.IsNullOrWhiteSpace(rawToken))
            return ResultsData<bool>.Error("Token de recuperação inválido.");

        if (newPassword.Length < 6)
            return ResultsData<bool>.Error("A nova senha deve ter no mínimo 6 caracteres.");

        var hash = _tokenService.HashToken(rawToken);
        var tokenRecord = await _context.AccountTokens
            .Include(t => t.Account)
            .FirstOrDefaultAsync(t =>
                t.TokenHash == hash &&
                t.Type == AccountTokenTypes.PasswordReset,
                cancellationToken);

        if (tokenRecord == null || tokenRecord.UsedAt != null || tokenRecord.ExpiresAt <= DateTime.UtcNow)
            return ResultsData<bool>.Error("Link de recuperação inválido ou expirado. Solicite um novo link.");

        var now = DateTime.UtcNow;
        tokenRecord.UsedAt = now;
        tokenRecord.Account.PasswordHash = _passwordHasher.HashPassword(tokenRecord.Account, newPassword);

        // Revogar todos os refresh tokens ativos da conta por segurança
        var activeRefreshTokens = await _context.RefreshTokens
            .Where(rt => rt.AccountId == tokenRecord.AccountId && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var rt in activeRefreshTokens)
        {
            rt.RevokedAt = now;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return new ResultsData<bool>(true, true, "Senha redefinida com sucesso! Faça login com sua nova senha.");
    }

    public async Task<ResultsData<AuthUserDto>> UpdateStoreProfileAsync(
        int accountId,
        UpdateStoreProfileRequest request,
        CancellationToken cancellationToken)
    {
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == accountId && a.IsActive, cancellationToken);

        if (account == null)
            return ResultsData<AuthUserDto>.Error("Conta não encontrada.");

        if (request.CatalogEnabled && !account.EmailVerified)
            return ResultsData<AuthUserDto>.Error("Confirme seu e-mail antes de publicar sua Vitrine Online.");

        var oldLogoPublicId = account.StoreLogoPublicId;
        var oldBannerPublicId = account.StoreBannerImagePublicId;
        var oldAllCategoryPublicId = account.StoreAllCategoryImagePublicId;

        account.CatalogEnabled = request.CatalogEnabled;
        account.StoreName = string.IsNullOrWhiteSpace(request.StoreName) ? null : request.StoreName.Trim();
        account.StoreBio = string.IsNullOrWhiteSpace(request.StoreBio) ? null : request.StoreBio.Trim();
        account.StoreWhatsApp = string.IsNullOrWhiteSpace(request.StoreWhatsApp)
            ? null
            : Regex.Replace(request.StoreWhatsApp, "[^0-9]", string.Empty);

        account.StoreLogoUrl = string.IsNullOrWhiteSpace(request.StoreLogoUrl) ? null : request.StoreLogoUrl.Trim();
        account.StoreLogoPublicId = string.IsNullOrWhiteSpace(request.StoreLogoUrl) || string.IsNullOrWhiteSpace(request.StoreLogoPublicId)
            ? null
            : request.StoreLogoPublicId.Trim();

        account.StoreBannerTitle = string.IsNullOrWhiteSpace(request.StoreBannerTitle) ? null : request.StoreBannerTitle.Trim();
        account.StoreBannerSubtitle = string.IsNullOrWhiteSpace(request.StoreBannerSubtitle) ? null : request.StoreBannerSubtitle.Trim();
        account.StoreBannerImageUrl = string.IsNullOrWhiteSpace(request.StoreBannerImageUrl) ? null : request.StoreBannerImageUrl.Trim();
        account.StoreBannerImagePublicId = string.IsNullOrWhiteSpace(request.StoreBannerImageUrl) || string.IsNullOrWhiteSpace(request.StoreBannerImagePublicId)
            ? null
            : request.StoreBannerImagePublicId.Trim();

        account.StoreAllCategoryImageUrl = string.IsNullOrWhiteSpace(request.StoreAllCategoryImageUrl)
            ? null
            : request.StoreAllCategoryImageUrl.Trim();
        account.StoreAllCategoryImagePublicId = string.IsNullOrWhiteSpace(request.StoreAllCategoryImageUrl) || string.IsNullOrWhiteSpace(request.StoreAllCategoryImagePublicId)
            ? null
            : request.StoreAllCategoryImagePublicId.Trim();

        var trimmedAllIcon = (request.StoreAllCategoryIconKey ?? string.Empty).Trim().ToLowerInvariant();
        account.StoreAllCategoryIconKey = string.IsNullOrWhiteSpace(trimmedAllIcon)
            ? null
            : (trimmedAllIcon.Length > 60 ? trimmedAllIcon[..60] : trimmedAllIcon);

        if (request.StoreCustomColors != null)
        {
            var colorValidation = StorefrontConfigHelper.ValidateAndSerializeCustomColors(request.StoreCustomColors);
            if (!colorValidation.IsValid)
                return ResultsData<AuthUserDto>.Error(colorValidation.Error!);

            account.StoreCustomColorsJson = colorValidation.SerializedJson;
        }

        if (request.StoreCheckoutFields != null)
        {
            var validation = StorefrontConfigHelper.ValidateAndSerializeCheckoutFields(request.StoreCheckoutFields);
            if (!validation.IsValid)
                return ResultsData<AuthUserDto>.Error(validation.Error!);

            account.StoreCheckoutFieldsJson = validation.SerializedJson;
        }

        account.StorePromoTitle = string.IsNullOrWhiteSpace(request.StorePromoTitle) ? null : request.StorePromoTitle.Trim();
        account.StorePromoSubtitle = string.IsNullOrWhiteSpace(request.StorePromoSubtitle) ? null : request.StorePromoSubtitle.Trim();

        var trimmedAnnouncement = (request.StoreAnnouncementBar ?? string.Empty).Trim();
        account.StoreAnnouncementBar = string.IsNullOrWhiteSpace(trimmedAnnouncement)
            ? null
            : (trimmedAnnouncement.Length > 180 ? trimmedAnnouncement[..180] : trimmedAnnouncement);

        var trimmedGreeting = (request.StoreWhatsAppGreeting ?? string.Empty).Trim();
        account.StoreWhatsAppGreeting = string.IsNullOrWhiteSpace(trimmedGreeting)
            ? null
            : (trimmedGreeting.Length > 240 ? trimmedGreeting[..240] : trimmedGreeting);

        if (!string.IsNullOrWhiteSpace(request.StoreTheme))
            account.StoreTheme = StorefrontConfigHelper.NormalizeTheme(request.StoreTheme);

        if (account.StoreTheme == "custom" && string.IsNullOrWhiteSpace(account.StoreCustomColorsJson))
        {
            account.StoreCustomColorsJson = StorefrontConfigHelper.ValidateAndSerializeCustomColors(new StoreCustomColorsDto()).SerializedJson;
        }

        if (!string.IsNullOrWhiteSpace(request.StoreBannerMode))
        {
            var trimmedMode = request.StoreBannerMode.Trim();
            if (!StorefrontConfigHelper.AllowedBannerModes.Contains(trimmedMode))
                return ResultsData<AuthUserDto>.Error("Modo de banner inválido.");

            account.StoreBannerMode = StorefrontConfigHelper.NormalizeBannerMode(trimmedMode);
        }

        if (request.StoreBannerRecipeId.HasValue)
        {
            var recipeExists = await _context.Recipes
                .AsNoTracking()
                .AnyAsync(r => r.Id == request.StoreBannerRecipeId.Value && r.OwnerId == account.Id, cancellationToken);

            if (!recipeExists)
                return ResultsData<AuthUserDto>.Error("Receita selecionada para o banner não encontrada.");

            account.StoreBannerRecipeId = request.StoreBannerRecipeId.Value;
        }
        else if (account.StoreBannerMode != "recipe" || request.StoreBannerRecipeId == null)
        {
            account.StoreBannerRecipeId = null;
        }

        if (request.ShowBanner.HasValue)
            account.ShowBanner = request.ShowBanner.Value;
        if (request.ShowFeaturedSection.HasValue)
            account.ShowFeaturedSection = request.ShowFeaturedSection.Value;
        if (request.ShowBestSellerBadge.HasValue)
            account.ShowBestSellerBadge = request.ShowBestSellerBadge.Value;
        if (request.ShowWeightAndYield.HasValue)
            account.ShowWeightAndYield = request.ShowWeightAndYield.Value;
        if (request.ShowProductQuestionButton.HasValue)
            account.ShowProductQuestionButton = request.ShowProductQuestionButton.Value;

        await _context.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(oldLogoPublicId)
            && !string.Equals(oldLogoPublicId, account.StoreLogoPublicId, StringComparison.Ordinal))
        {
            await _imageStorage.DeleteImageAsync(oldLogoPublicId, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(oldBannerPublicId)
            && !string.Equals(oldBannerPublicId, account.StoreBannerImagePublicId, StringComparison.Ordinal))
        {
            await _imageStorage.DeleteImageAsync(oldBannerPublicId, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(oldAllCategoryPublicId)
            && !string.Equals(oldAllCategoryPublicId, account.StoreAllCategoryImagePublicId, StringComparison.Ordinal))
        {
            await _imageStorage.DeleteImageAsync(oldAllCategoryPublicId, cancellationToken);
        }

        return new ResultsData<AuthUserDto>(MapUser(account), true, "Configurações da vitrine salvas com sucesso!");
    }

    public async Task<ResultsData<AuthUserDto>> UpdateOnboardingAsync(
        int accountId,
        bool completed,
        CancellationToken cancellationToken)
    {
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == accountId && a.IsActive, cancellationToken);

        if (account == null)
            return ResultsData<AuthUserDto>.Error("Conta não encontrada.");

        account.OnboardingCompleted = completed;
        await _context.SaveChangesAsync(cancellationToken);

        return ResultsData<AuthUserDto>.Success(MapUser(account));
    }

    private async Task CreateAndSendVerificationEmailAsync(Account account, CancellationToken cancellationToken)
    {
        var rawToken = _tokenService.GenerateRefreshToken();
        var hash = _tokenService.HashToken(rawToken);

        var existingUnused = await _context.AccountTokens
            .Where(t => t.AccountId == account.Id && t.Type == AccountTokenTypes.EmailVerification && t.UsedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var old in existingUnused)
        {
            old.UsedAt = DateTime.UtcNow;
        }

        _context.AccountTokens.Add(new AccountToken
        {
            AccountId = account.Id,
            Type = AccountTokenTypes.EmailVerification,
            TokenHash = hash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(24)
        });
        await _context.SaveChangesAsync(cancellationToken);

        var verifyUrl = $"{GetFrontendBaseUrl()}/verify-email?token={Uri.EscapeDataString(rawToken)}";
        await _emailService.SendEmailVerificationAsync(account.Email, account.DisplayName ?? account.Username, verifyUrl, cancellationToken);
    }

    private string GetFrontendBaseUrl()
    {
        var url = _configuration["FRONTEND_URL"];
        if (string.IsNullOrWhiteSpace(url))
            url = Environment.GetEnvironmentVariable("FRONTEND_URL");
        if (string.IsNullOrWhiteSpace(url))
            url = "http://localhost:5173";
        return url.Trim().TrimEnd('/');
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
        AvatarUrl = account.AvatarUrl,
        EmailVerified = account.EmailVerified,
        OnboardingCompleted = account.OnboardingCompleted,
        CatalogEnabled = account.CatalogEnabled,
        StoreName = account.StoreName,
        StoreBio = account.StoreBio,
        StoreWhatsApp = account.StoreWhatsApp,
        StoreLogoUrl = account.StoreLogoUrl,
        StoreLogoPublicId = account.StoreLogoPublicId,
        StoreBannerTitle = account.StoreBannerTitle,
        StoreBannerSubtitle = account.StoreBannerSubtitle,
        StoreBannerImageUrl = account.StoreBannerImageUrl,
        StoreBannerImagePublicId = account.StoreBannerImagePublicId,
        StorePromoTitle = account.StorePromoTitle,
        StorePromoSubtitle = account.StorePromoSubtitle,
        StoreTheme = StorefrontConfigHelper.NormalizeTheme(account.StoreTheme),
        StoreCustomColors = StorefrontConfigHelper.ParseCustomColors(account.StoreCustomColorsJson),
        StoreAllCategoryImageUrl = account.StoreAllCategoryImageUrl,
        StoreAllCategoryImagePublicId = account.StoreAllCategoryImagePublicId,
        StoreAllCategoryIconKey = account.StoreAllCategoryIconKey,
        StoreAnnouncementBar = account.StoreAnnouncementBar,
        StoreBannerMode = StorefrontConfigHelper.NormalizeBannerMode(account.StoreBannerMode),
        StoreBannerRecipeId = account.StoreBannerRecipeId,
        ShowBanner = account.ShowBanner,
        ShowFeaturedSection = account.ShowFeaturedSection,
        ShowBestSellerBadge = account.ShowBestSellerBadge,
        ShowWeightAndYield = account.ShowWeightAndYield,
        ShowProductQuestionButton = account.ShowProductQuestionButton,
        StoreWhatsAppGreeting = account.StoreWhatsAppGreeting,
        StoreCheckoutFields = StorefrontConfigHelper.ParseCheckoutFields(account.StoreCheckoutFieldsJson)
    };
}

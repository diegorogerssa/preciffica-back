using Application.Handlers.Auth;
using Domain.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[Route("api/auth")]
public class AuthController : BaseApiController
{
    private readonly AuthService _authService;
    private readonly ICurrentUserService _currentUser;
    private readonly IImageStorageService _imageStorage;

    public AuthController(
        AuthService authService,
        ICurrentUserService currentUser,
        IImageStorageService imageStorage)
    {
        _authService = authService;
        _currentUser = currentUser;
        _imageStorage = imageStorage;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(request, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.RefreshAsync(request, cancellationToken);
        if (!result.IsSuccess)
            return Unauthorized(result);
        return Ok(result);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.LogoutAsync(request, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var result = await _authService.GetMeAsync(_currentUser.AccountId, cancellationToken);
        if (!result.IsSuccess)
            return Unauthorized(result);
        return Ok(result);
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.VerifyEmailAsync(request, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("resend-verification")]
    [Authorize]
    public async Task<IActionResult> ResendVerification(CancellationToken cancellationToken)
    {
        var result = await _authService.ResendVerificationAsync(_currentUser.AccountId, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.ForgotPasswordAsync(request, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.ResetPasswordAsync(request, cancellationToken);
        return FromResult(result);
    }

    [HttpPut("store-profile")]
    [Authorize]
    public async Task<IActionResult> UpdateStoreProfile([FromBody] UpdateStoreProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.UpdateStoreProfileAsync(_currentUser.AccountId, request, cancellationToken);
        return FromResult(result);
    }

    [HttpPatch("onboarding")]
    [Authorize]
    public async Task<IActionResult> UpdateOnboarding([FromBody] UpdateOnboardingRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.UpdateOnboardingAsync(_currentUser.AccountId, request.Completed, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("store-image")]
    [Authorize]
    public async Task<IActionResult> UploadStoreImage(IFormFile file, CancellationToken cancellationToken)
    {
        var result = await ImageUploadHelper.UploadValidatedAsync(
            file,
            _imageStorage,
            _currentUser.AccountId,
            "store",
            cancellationToken);
        return FromResult(result);
    }
}

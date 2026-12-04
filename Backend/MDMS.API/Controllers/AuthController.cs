using MDMS.Application.DTOs.Auth;
using MDMS.Application.Interfaces;
using MDMS.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IHostEnvironment _environment;

    public AuthController(
        IAuthService authService,
        ICurrentUserService currentUserService,
        IHostEnvironment environment)
    {
        _authService = authService;
        _currentUserService = currentUserService;
        _environment = environment;
    }

    [AllowAnonymous]
    [HttpGet("dev-mailbox")]
    public IActionResult GetDevMailbox()
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        return Ok(DevMailboxStore.GetAll());
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken ct)
    {
        var result = await _authService.LoginAsync(request, ct);
        return Ok(result);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var identityUserId = _currentUserService.IdentityUserId
            ?? throw new UnauthorizedAccessException("Authenticated user not found.");

        await _authService.LogoutAsync(identityUserId, ct);
        return Ok(new AuthMessageResponseDto("Logged out successfully."));
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request, CancellationToken ct)
    {
        await _authService.ForgotPasswordAsync(request, ct);
        return Ok(new AuthMessageResponseDto("If the account exists, a password reset link has been sent."));
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request, CancellationToken ct)
    {
        await _authService.ResetPasswordAsync(request, ct);
        return Ok(new AuthMessageResponseDto("Password has been reset successfully."));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken ct)
    {
        var identityUserId = _currentUserService.IdentityUserId
            ?? throw new UnauthorizedAccessException("Authenticated user not found.");

        await _authService.ChangePasswordAsync(identityUserId, request, ct);
        return Ok(new AuthMessageResponseDto("Password changed successfully."));
    }
}

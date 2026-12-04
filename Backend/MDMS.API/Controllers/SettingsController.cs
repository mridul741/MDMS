using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class SettingsController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;
    private readonly IZoneAdminReadService _zoneAdminReadService;
    private readonly IEnterpriseAdminReadService _enterpriseAdminReadService;
    private readonly ICurrentUserService _currentUser;

    public SettingsController(
        IEndUserReadService endUserReadService,
        IZoneAdminReadService zoneAdminReadService,
        IEnterpriseAdminReadService enterpriseAdminReadService,
        ICurrentUserService currentUser)
    {
        _endUserReadService = endUserReadService;
        _zoneAdminReadService = zoneAdminReadService;
        _enterpriseAdminReadService = enterpriseAdminReadService;
        _currentUser = currentUser;
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken = default)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        var result = await _endUserReadService.GetProfileAsync(user.DomainUserId, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = "User profile was not found." })
            : Ok(result);
    }

    [Authorize(Policy = "ZoneAdminOrEnterprise")]
    [HttpGet("zone")]
    public async Task<IActionResult> GetZoneSettings(
        [FromQuery] int? zoneId = null,
        CancellationToken cancellationToken = default)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        var effectiveZoneId = zoneId;
        if (user.Role == "ZoneAdmin")
        {
            if (zoneId.HasValue && zoneId.Value != user.ZoneId)
            {
                throw new UnauthorizedAccessException("Zone Admin cannot view settings for another zone.");
            }
            effectiveZoneId = user.ZoneId ?? throw new UnauthorizedAccessException("Zone Admin has no assigned zone.");
        }

        var result = await _zoneAdminReadService.GetZoneSettingsAsync(effectiveZoneId, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = "Zone settings were not found." })
            : Ok(result);
    }

    [Authorize(Policy = "EnterpriseOnly")]
    [HttpGet("enterprise")]
    public async Task<IActionResult> GetEnterpriseSettings(CancellationToken cancellationToken = default)
    {
        await RequireActiveUserAsync(cancellationToken);
        var result = await _enterpriseAdminReadService.GetEnterpriseSettingsAsync(cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = "Enterprise settings were not found." })
            : Ok(result);
    }

    private async Task<CurrentUserContext> RequireActiveUserAsync(CancellationToken ct)
    {
        var user = await _currentUser.GetCurrentUserAsync(ct)
            ?? throw new UnauthorizedAccessException("User account is not available.");
        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("This account is deactivated.");
        }
        return user;
    }
}

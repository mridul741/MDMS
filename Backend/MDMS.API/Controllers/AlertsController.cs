using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class AlertsController : ControllerBase
{
    private readonly IZoneAdminReadService _zoneAdminReadService;
    private readonly ICurrentUserService _currentUser;

    public AlertsController(IZoneAdminReadService zoneAdminReadService, ICurrentUserService currentUser)
    {
        _zoneAdminReadService = zoneAdminReadService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAlerts(
        [FromQuery] string? scope = null,
        [FromQuery] int? zoneId = null,
        [FromQuery] string? severity = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDir = null,
        CancellationToken cancellationToken = default)
    {
        var user = await _currentUser.GetCurrentUserAsync(cancellationToken)
            ?? throw new UnauthorizedAccessException("User account is not available.");
        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("This account is deactivated.");
        }

        int? effectiveZoneId = zoneId;
        int? customerId = null;

        if (user.Role is "Customer" or "EndUser")
        {
            customerId = user.DomainUserId;
            effectiveZoneId = null;
            scope = null;
        }
        else if (user.Role == "ZoneAdmin")
        {
            if (zoneId.HasValue && zoneId.Value != user.ZoneId)
            {
                throw new UnauthorizedAccessException("Zone Admin cannot access alerts in another zone.");
            }
            effectiveZoneId = user.ZoneId ?? throw new UnauthorizedAccessException("Zone Admin has no assigned zone.");
            scope = "zone";
        }
        else if (user.Role != "EnterpriseAdmin")
        {
            throw new UnauthorizedAccessException("Role is not authorized to view alerts.");
        }

        var result = await _zoneAdminReadService.GetAlertsAsync(
            scope, effectiveZoneId, severity, status, page, pageSize, search, sortBy, sortDir, cancellationToken, customerId);
        return Ok(result);
    }
}

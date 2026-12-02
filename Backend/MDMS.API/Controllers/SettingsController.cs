using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SettingsController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;
    private readonly IZoneAdminReadService _zoneAdminReadService;
    private readonly IEnterpriseAdminReadService _enterpriseAdminReadService;

    public SettingsController(
        IEndUserReadService endUserReadService,
        IZoneAdminReadService zoneAdminReadService,
        IEnterpriseAdminReadService enterpriseAdminReadService)
    {
        _endUserReadService = endUserReadService;
        _zoneAdminReadService = zoneAdminReadService;
        _enterpriseAdminReadService = enterpriseAdminReadService;
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile(
        [FromQuery] int? userId,
        CancellationToken cancellationToken = default)
    {
        var result = await _endUserReadService.GetProfileAsync(userId, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = "User profile was not found." })
            : Ok(result);
    }

    [HttpGet("zone")]
    public async Task<IActionResult> GetZoneSettings(
        [FromQuery] int? zoneId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _zoneAdminReadService.GetZoneSettingsAsync(zoneId, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = "Zone settings were not found." })
            : Ok(result);
    }

    [HttpGet("enterprise")]
    public async Task<IActionResult> GetEnterpriseSettings(CancellationToken cancellationToken = default)
    {
        var result = await _enterpriseAdminReadService.GetEnterpriseSettingsAsync(cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = "Enterprise settings were not found." })
            : Ok(result);
    }
}

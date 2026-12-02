using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AlertsController : ControllerBase
{
    private readonly IZoneAdminReadService _zoneAdminReadService;

    public AlertsController(IZoneAdminReadService zoneAdminReadService)
    {
        _zoneAdminReadService = zoneAdminReadService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAlerts(
        [FromQuery] string? scope = null,
        [FromQuery] int? zoneId = null,
        [FromQuery] string? severity = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _zoneAdminReadService.GetAlertsAsync(
            scope, zoneId, severity, status, page, pageSize, cancellationToken);
        return Ok(result);
    }
}

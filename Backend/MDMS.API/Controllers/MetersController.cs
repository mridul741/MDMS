using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class MetersController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;
    private readonly IZoneAdminReadService _zoneAdminReadService;

    public MetersController(
        IEndUserReadService endUserReadService,
        IZoneAdminReadService zoneAdminReadService)
    {
        _endUserReadService = endUserReadService;
        _zoneAdminReadService = zoneAdminReadService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMeters(
        [FromQuery] string? scope = null,
        [FromQuery] int? zoneId = null,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _zoneAdminReadService.GetMetersAsync(
            scope, zoneId, search, status, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetMeterById(int id, CancellationToken cancellationToken)
    {
        var result = await _zoneAdminReadService.GetMeterByIdAsync(id, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = $"Meter {id} was not found." })
            : Ok(result);
    }

    [HttpGet("{id:int}/readings")]
    public async Task<IActionResult> GetMeterReadings(
        int id,
        [FromQuery] string range = "Week",
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _endUserReadService.GetMeterReadingsAsync(id, range, startDate, endDate, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = $"Meter {id} was not found." })
            : Ok(result);
    }
}

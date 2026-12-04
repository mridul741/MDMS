using MDMS.Application.DTOs.Crud;
using MDMS.Application.DTOs.Operations;
using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class MetersController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;
    private readonly IZoneAdminReadService _zoneAdminReadService;
    private readonly ICrudWriteService _crudWriteService;
    private readonly IOperationsService _operationsService;
    private readonly ICurrentUserService _currentUser;

    public MetersController(
        IEndUserReadService endUserReadService,
        IZoneAdminReadService zoneAdminReadService,
        ICrudWriteService crudWriteService,
        IOperationsService operationsService,
        ICurrentUserService currentUser)
    {
        _endUserReadService = endUserReadService;
        _zoneAdminReadService = zoneAdminReadService;
        _crudWriteService = crudWriteService;
        _operationsService = operationsService;
        _currentUser = currentUser;
    }

    [Authorize(Policy = "ZoneAdminOrEnterprise")]
    [HttpGet]
    public async Task<IActionResult> GetMeters(
        [FromQuery] string? scope = null,
        [FromQuery] int? zoneId = null,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDir = null,
        CancellationToken cancellationToken = default)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        int? effectiveZoneId = zoneId;
        if (user.Role == "ZoneAdmin")
        {
            if (zoneId.HasValue && zoneId.Value != user.ZoneId)
            {
                throw new UnauthorizedAccessException("Zone Admin cannot access another zone's meters.");
            }
            effectiveZoneId = user.ZoneId ?? throw new UnauthorizedAccessException("Zone Admin has no assigned zone.");
            scope = "zone";
        }

        var result = await _zoneAdminReadService.GetMetersAsync(
            scope, effectiveZoneId, search, status, page, pageSize, sortBy, sortDir, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = "ZoneAdminOrEnterprise")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetMeterById(int id, CancellationToken cancellationToken)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        var result = await _zoneAdminReadService.GetMeterByIdAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound(new { status = 404, title = "Not Found", detail = $"Meter {id} was not found." });
        }

        if (user.Role == "ZoneAdmin" && result.ZoneId != user.ZoneId)
        {
            throw new UnauthorizedAccessException("Zone Admin cannot access a meter in another zone.");
        }

        return Ok(result);
    }

    [Authorize(Policy = "ZoneAdminOrEnterprise")]
    [HttpPost]
    public async Task<IActionResult> CreateMeter(
        [FromBody] CreateMeterRequestDto request,
        CancellationToken cancellationToken)
    {
        var actor = await RequireActiveUserAsync(cancellationToken);
        var created = await _crudWriteService.CreateMeterAsync(request, actor, cancellationToken);
        return CreatedAtAction(nameof(GetMeterById), new { id = created.Id }, created);
    }

    [Authorize(Policy = "ZoneAdminOrEnterprise")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateMeter(
        int id,
        [FromBody] UpdateMeterRequestDto request,
        CancellationToken cancellationToken)
    {
        var actor = await RequireActiveUserAsync(cancellationToken);
        var updated = await _crudWriteService.UpdateMeterAsync(id, request, actor, cancellationToken);
        return Ok(updated);
    }

    [Authorize(Policy = "ZoneAdminOrEnterprise")]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateMeterStatus(
        int id,
        [FromBody] UpdateStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var actor = await RequireActiveUserAsync(cancellationToken);
        var result = await _crudWriteService.UpdateMeterStatusAsync(id, request, actor, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = "ZoneAdminOrEnterprise")]
    [HttpPost("bulk-deactivate")]
    public async Task<IActionResult> BulkDeactivateMeters(
        [FromBody] BulkDeactivateRequestDto request,
        CancellationToken cancellationToken)
    {
        var actor = await RequireActiveUserAsync(cancellationToken);
        var result = await _operationsService.BulkDeactivateMetersAsync(request, actor, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}/readings")]
    public async Task<IActionResult> GetMeterReadings(
        int id,
        [FromQuery] string range = "Week",
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        var meter = await _zoneAdminReadService.GetMeterByIdAsync(id, cancellationToken);
        if (meter is null)
        {
            return NotFound(new { status = 404, title = "Not Found", detail = $"Meter {id} was not found." });
        }

        if (user.Role == "Customer" && meter.OwnerId != user.DomainUserId)
        {
            throw new UnauthorizedAccessException("You cannot access another customer's meter readings.");
        }

        if (user.Role == "ZoneAdmin" && meter.ZoneId != user.ZoneId)
        {
            throw new UnauthorizedAccessException("Zone Admin cannot access meter readings in another zone.");
        }

        var result = await _endUserReadService.GetMeterReadingsAsync(id, range, startDate, endDate, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = $"Meter {id} was not found." })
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

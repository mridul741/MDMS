using MDMS.Application.DTOs.Crud;
using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class ZonesController : ControllerBase
{
    private readonly IEnterpriseAdminReadService _enterpriseAdminReadService;
    private readonly ICrudWriteService _crudWriteService;
    private readonly IOperationsService _operationsService;
    private readonly ICurrentUserService _currentUser;

    public ZonesController(
        IEnterpriseAdminReadService enterpriseAdminReadService,
        ICrudWriteService crudWriteService,
        IOperationsService operationsService,
        ICurrentUserService currentUser)
    {
        _enterpriseAdminReadService = enterpriseAdminReadService;
        _crudWriteService = crudWriteService;
        _operationsService = operationsService;
        _currentUser = currentUser;
    }

    [Authorize(Policy = "EnterpriseOnly")]
    [HttpGet]
    public async Task<IActionResult> GetZones(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDir = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _enterpriseAdminReadService.GetZonesAsync(search, status, sortBy, sortDir, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = "ZoneAdminOrEnterprise")]
    [HttpGet("map")]
    public async Task<IActionResult> GetZoneMap(CancellationToken cancellationToken = default)
    {
        var actor = await RequireActiveActorAsync(cancellationToken);
        var markers = await _operationsService.GetZoneMapMarkersAsync(actor, cancellationToken);
        return Ok(markers);
    }

    [Authorize(Policy = "EnterpriseOnly")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetZoneById(int id, CancellationToken cancellationToken)
    {
        var result = await _enterpriseAdminReadService.GetZoneByIdAsync(id, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = $"Zone {id} was not found." })
            : Ok(result);
    }

    [Authorize(Policy = "EnterpriseOnly")]
    [HttpPost]
    public async Task<IActionResult> CreateZone(
        [FromBody] CreateZoneRequestDto request,
        CancellationToken cancellationToken)
    {
        var actor = await RequireActiveActorAsync(cancellationToken);
        var created = await _crudWriteService.CreateZoneAsync(request, actor, cancellationToken);
        return CreatedAtAction(nameof(GetZoneById), new { id = created.Id }, created);
    }

    [Authorize(Policy = "EnterpriseOnly")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateZone(
        int id,
        [FromBody] UpdateZoneRequestDto request,
        CancellationToken cancellationToken)
    {
        var actor = await RequireActiveActorAsync(cancellationToken);
        var updated = await _crudWriteService.UpdateZoneAsync(id, request, actor, cancellationToken);
        return Ok(updated);
    }

    [Authorize(Policy = "EnterpriseOnly")]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateZoneStatus(
        int id,
        [FromBody] UpdateStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var actor = await RequireActiveActorAsync(cancellationToken);
        var result = await _crudWriteService.UpdateZoneStatusAsync(id, request, actor, cancellationToken);
        return Ok(result);
    }

    private async Task<CurrentUserContext> RequireActiveActorAsync(CancellationToken ct)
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

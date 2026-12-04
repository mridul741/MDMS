using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "ZoneAdminOrEnterprise")]
[ApiController]
[Route("api/[controller]")]
public sealed class CustomersController : ControllerBase
{
    private readonly IZoneAdminReadService _zoneAdminReadService;
    private readonly ICurrentUserService _currentUser;

    public CustomersController(IZoneAdminReadService zoneAdminReadService, ICurrentUserService currentUser)
    {
        _zoneAdminReadService = zoneAdminReadService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] int? zoneId = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        var effectiveZoneId = zoneId;
        if (user.Role == "ZoneAdmin")
        {
            if (zoneId.HasValue && zoneId.Value != user.ZoneId)
            {
                throw new UnauthorizedAccessException("Zone Admin cannot access customers in another zone.");
            }
            effectiveZoneId = user.ZoneId ?? throw new UnauthorizedAccessException("Zone Admin has no assigned zone.");
        }

        var result = await _zoneAdminReadService.GetCustomersAsync(effectiveZoneId, search, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCustomerById(int id, CancellationToken cancellationToken)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        var result = await _zoneAdminReadService.GetCustomerByIdAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound(new { status = 404, title = "Not Found", detail = $"Customer {id} was not found." });
        }

        if (user.Role == "ZoneAdmin" && result.ZoneId != user.ZoneId)
        {
            throw new UnauthorizedAccessException("Zone Admin cannot access a customer in another zone.");
        }

        return Ok(result);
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

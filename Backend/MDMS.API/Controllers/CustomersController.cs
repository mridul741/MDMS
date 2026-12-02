using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CustomersController : ControllerBase
{
    private readonly IZoneAdminReadService _zoneAdminReadService;

    public CustomersController(IZoneAdminReadService zoneAdminReadService)
    {
        _zoneAdminReadService = zoneAdminReadService;
    }

    [HttpGet]
    public async Task<IActionResult> GetCustomers(
        [FromQuery] int? zoneId = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _zoneAdminReadService.GetCustomersAsync(zoneId, search, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCustomerById(int id, CancellationToken cancellationToken)
    {
        var result = await _zoneAdminReadService.GetCustomerByIdAsync(id, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = $"Customer {id} was not found." })
            : Ok(result);
    }
}

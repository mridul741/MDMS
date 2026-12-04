using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "EnterpriseOnly")]
[ApiController]
[Route("api/[controller]")]
public sealed class ZonesController : ControllerBase
{
    private readonly IEnterpriseAdminReadService _enterpriseAdminReadService;

    public ZonesController(IEnterpriseAdminReadService enterpriseAdminReadService)
    {
        _enterpriseAdminReadService = enterpriseAdminReadService;
    }

    [HttpGet]
    public async Task<IActionResult> GetZones(CancellationToken cancellationToken)
    {
        var result = await _enterpriseAdminReadService.GetZonesAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetZoneById(int id, CancellationToken cancellationToken)
    {
        var result = await _enterpriseAdminReadService.GetZoneByIdAsync(id, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = $"Zone {id} was not found." })
            : Ok(result);
    }
}

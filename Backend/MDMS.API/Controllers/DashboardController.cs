using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class DashboardController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;

    public DashboardController(IEndUserReadService endUserReadService)
    {
        _endUserReadService = endUserReadService;
    }

    [HttpGet("end-user")]
    public async Task<IActionResult> GetEndUserDashboard(
        [FromQuery] int? customerId,
        CancellationToken cancellationToken)
    {
        var result = await _endUserReadService.GetDashboardAsync(customerId, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = "End-user dashboard data was not found." })
            : Ok(result);
    }
}

using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class MetersController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;

    public MetersController(IEndUserReadService endUserReadService)
    {
        _endUserReadService = endUserReadService;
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

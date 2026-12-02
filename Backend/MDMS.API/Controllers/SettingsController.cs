using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SettingsController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;

    public SettingsController(IEndUserReadService endUserReadService)
    {
        _endUserReadService = endUserReadService;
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
}

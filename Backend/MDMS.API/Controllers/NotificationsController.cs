using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class NotificationsController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;

    public NotificationsController(IEndUserReadService endUserReadService)
    {
        _endUserReadService = endUserReadService;
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] int? userId,
        [FromQuery] bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _endUserReadService.GetNotificationsAsync(userId, unreadOnly, cancellationToken);
        return Ok(result);
    }
}

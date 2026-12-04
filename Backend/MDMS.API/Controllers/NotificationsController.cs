using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class NotificationsController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;
    private readonly ICurrentUserService _currentUser;

    public NotificationsController(IEndUserReadService endUserReadService, ICurrentUserService currentUser)
    {
        _endUserReadService = endUserReadService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        var user = await _currentUser.GetCurrentUserAsync(cancellationToken)
            ?? throw new UnauthorizedAccessException("User account is not available.");
        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("This account is deactivated.");
        }

        var result = await _endUserReadService.GetNotificationsAsync(user.DomainUserId, unreadOnly, cancellationToken);
        return Ok(result);
    }
}

using MDMS.Application.DTOs.MeterCommands;
using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "ZoneAdminOrEnterprise")]
[ApiController]
[Route("api/meter-commands")]
public sealed class MeterCommandsController : ControllerBase
{
    private readonly IBulkCommandService _bulkCommandService;
    private readonly ICurrentUserService _currentUser;

    public MeterCommandsController(IBulkCommandService bulkCommandService, ICurrentUserService currentUser)
    {
        _bulkCommandService = bulkCommandService;
        _currentUser = currentUser;
    }

    [HttpPost("bulk")]
    public async Task<IActionResult> CreateBulkCommand(
        [FromBody] BulkMeterCommandRequestDto request,
        CancellationToken ct = default)
    {
        var actor = await RequireActiveActorAsync(ct);
        var created = await _bulkCommandService.CreateBulkCommandAsync(request, actor, ct);
        return CreatedAtAction(nameof(GetBulkCommandSummary), new { requestId = created.RequestId }, created);
    }

    [HttpGet("{requestId:int}")]
    public async Task<IActionResult> GetBulkCommandSummary(int requestId, CancellationToken ct = default)
    {
        var actor = await RequireActiveActorAsync(ct);
        var summary = await _bulkCommandService.GetBulkCommandSummaryAsync(requestId, actor, ct);
        return summary is null
            ? NotFound(new { status = 404, title = "Not Found", detail = $"Bulk command request {requestId} was not found." })
            : Ok(summary);
    }

    [HttpGet("{requestId:int}/commands")]
    public async Task<IActionResult> GetBulkCommandItems(int requestId, CancellationToken ct = default)
    {
        var actor = await RequireActiveActorAsync(ct);
        var items = await _bulkCommandService.GetBulkCommandItemsAsync(requestId, actor, ct);
        return items is null
            ? NotFound(new { status = 404, title = "Not Found", detail = $"Bulk command request {requestId} was not found." })
            : Ok(items);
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

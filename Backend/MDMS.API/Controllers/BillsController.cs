using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "EndUserOnly")]
[ApiController]
[Route("api/[controller]")]
public sealed class BillsController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;
    private readonly ICurrentUserService _currentUser;

    public BillsController(IEndUserReadService endUserReadService, ICurrentUserService currentUser)
    {
        _endUserReadService = endUserReadService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetBills(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var user = await _currentUser.GetCurrentUserAsync(cancellationToken)
            ?? throw new UnauthorizedAccessException("User account is not available.");
        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("This account is deactivated.");
        }

        var result = await _endUserReadService.GetBillsAsync(user.DomainUserId, status, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetBillById(int id, CancellationToken cancellationToken)
    {
        var user = await _currentUser.GetCurrentUserAsync(cancellationToken)
            ?? throw new UnauthorizedAccessException("User account is not available.");
        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("This account is deactivated.");
        }

        var result = await _endUserReadService.GetBillByIdAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound(new { status = 404, title = "Not Found", detail = $"Bill {id} was not found." });
        }

        if (result.CustomerId != user.DomainUserId)
        {
            throw new UnauthorizedAccessException("You cannot access another customer's bill.");
        }

        return Ok(result);
    }
}

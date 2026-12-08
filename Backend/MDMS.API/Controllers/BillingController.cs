using MDMS.Application.DTOs.Bills;
using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize(Policy = "ZoneAdminOrEnterprise")]
[ApiController]
[Route("api/[controller]")]
public sealed class BillingController : ControllerBase
{
    private readonly IBillingService _billingService;
    private readonly ICurrentUserService _currentUser;

    public BillingController(IBillingService billingService, ICurrentUserService currentUser)
    {
        _billingService = billingService;
        _currentUser = currentUser;
    }

    [HttpPost("generate")]
    public async Task<IActionResult> GenerateBill(
        [FromBody] GenerateBillRequestDto request,
        CancellationToken ct)
    {
        var actor = await _currentUser.GetCurrentUserAsync(ct)
            ?? throw new UnauthorizedAccessException("User account is not available.");
        if (!actor.IsActive)
        {
            throw new UnauthorizedAccessException("This account is deactivated.");
        }

        var bill = await _billingService.GenerateBillAsync(request, actor, ct);
        return CreatedAtAction(nameof(BillsController.GetBillById), "Bills", new { id = bill.Id }, bill);
    }
}

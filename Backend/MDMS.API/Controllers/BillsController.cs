using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class BillsController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;

    public BillsController(IEndUserReadService endUserReadService)
    {
        _endUserReadService = endUserReadService;
    }

    [HttpGet]
    public async Task<IActionResult> GetBills(
        [FromQuery] int? customerId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _endUserReadService.GetBillsAsync(customerId, status, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetBillById(int id, CancellationToken cancellationToken)
    {
        var result = await _endUserReadService.GetBillByIdAsync(id, cancellationToken);
        return result is null
            ? NotFound(new { status = 404, title = "Not Found", detail = $"Bill {id} was not found." })
            : Ok(result);
    }
}

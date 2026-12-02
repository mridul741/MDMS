using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class UsersController : ControllerBase
{
    private readonly IEnterpriseAdminReadService _enterpriseAdminReadService;

    public UsersController(IEnterpriseAdminReadService enterpriseAdminReadService)
    {
        _enterpriseAdminReadService = enterpriseAdminReadService;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int? year = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _enterpriseAdminReadService.GetUsersAsync(year, cancellationToken);
        return Ok(result);
    }
}

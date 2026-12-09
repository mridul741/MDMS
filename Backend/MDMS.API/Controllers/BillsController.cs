using MDMS.Application.DTOs.Bills;
using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class BillsController : ControllerBase
{
    private readonly IEndUserReadService _endUserReadService;
    private readonly IOperationsService _operationsService;
    private readonly IBillingService _billingService;
    private readonly IMockPaymentService _mockPaymentService;
    private readonly IRazorpayPaymentService _razorpayPaymentService;
    private readonly ICurrentUserService _currentUser;

    public BillsController(
        IEndUserReadService endUserReadService,
        IOperationsService operationsService,
        IBillingService billingService,
        IMockPaymentService mockPaymentService,
        IRazorpayPaymentService razorpayPaymentService,
        ICurrentUserService currentUser)
    {
        _endUserReadService = endUserReadService;
        _operationsService = operationsService;
        _billingService = billingService;
        _mockPaymentService = mockPaymentService;
        _razorpayPaymentService = razorpayPaymentService;
        _currentUser = currentUser;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetBills(
        [FromQuery] int? zoneId = null,
        [FromQuery] int? customerId = null,
        [FromQuery] string? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDir = null,
        CancellationToken cancellationToken = default)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        var result = await _billingService.GetScopedBillsAsync(
            user, zoneId, customerId, status, page, pageSize, search, sortBy, sortDir, cancellationToken);
        return Ok(result);
    }

    [Authorize(Policy = "EndUserOnly")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetBillById(int id, CancellationToken cancellationToken)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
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

    [HttpGet("{id:int}/pdf")]
    public async Task<IActionResult> DownloadBillPdf(int id, CancellationToken cancellationToken)
    {
        var actor = await RequireActiveUserAsync(cancellationToken);
        var file = await _operationsService.GenerateBillPdfAsync(id, actor, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [Authorize(Policy = "EndUserOnly")]
    [HttpPost("{id:int}/payments/mock")]
    public async Task<IActionResult> ProcessMockPayment(
        int id,
        [FromBody] MockPaymentRequestDto request,
        CancellationToken cancellationToken)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        var result = await _mockPaymentService.ProcessMockPaymentAsync(id, request, user, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}/payments/receipt")]
    public async Task<IActionResult> DownloadPaymentReceipt(
        int id,
        [FromQuery] int? transactionId = null,
        CancellationToken cancellationToken = default)
    {
        var actor = await RequireActiveUserAsync(cancellationToken);
        var file = await _mockPaymentService.GeneratePaymentReceiptPdfAsync(id, transactionId, actor, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [Authorize(Policy = "EndUserOnly")]
    [HttpPost("{id:int}/payments/razorpay/order")]
    public async Task<IActionResult> CreateRazorpayOrder(int id, CancellationToken cancellationToken)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        var order = await _razorpayPaymentService.CreateOrderAsync(id, user, cancellationToken);
        return Ok(order);
    }

    [Authorize(Policy = "EndUserOnly")]
    [HttpPost("{id:int}/payments/razorpay/verify")]
    public async Task<IActionResult> VerifyRazorpayPayment(
        int id,
        [FromBody] VerifyRazorpayPaymentRequestDto request,
        CancellationToken cancellationToken)
    {
        var user = await RequireActiveUserAsync(cancellationToken);
        var result = await _razorpayPaymentService.VerifyAndRecordPaymentAsync(id, request, user, cancellationToken);
        return Ok(result);
    }

    private async Task<CurrentUserContext> RequireActiveUserAsync(CancellationToken ct)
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

using MDMS.Frontend.Models;
using MDMS.Frontend.Services.ApiClient;
using MDMS.Frontend.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers
{
    [Authorize(Roles = "Customer")]
    public class EndUserController : Controller
    {
        private readonly IMdmsApiClient _apiClient;
        private readonly ILogger<EndUserController> _logger;

        public EndUserController(IMdmsApiClient apiClient, ILogger<EndUserController> logger)
        {
            _apiClient = apiClient;
            _logger = logger;
        }

        public async Task<IActionResult> Dashboard(int? customerId = null, CancellationToken ct = default)
        {
            try
            {
                var dto = await _apiClient.GetEndUserDashboardAsync(customerId, ct);
                if (dto is null)
                {
                    ViewBag.ApiError = "No end-user dashboard data was returned by the backend API.";
                    return View(new EndUserDashboardViewModel());
                }

                var vm = new EndUserDashboardViewModel
                {
                    CustomerId = dto.CustomerId,
                    CustomerName = dto.CustomerName,
                    ZoneName = dto.ZoneName,
                    SourceMeterId = dto.SourceMeterId,
                    MeterNumber = dto.SourceMeterNumber,
                    CurrentConsumption = dto.CurrentConsumptionKwh,
                    CurrentMonthBill = dto.CurrentMonthBillAmount,
                    BillDueDate = dto.CurrentMonthDueDate,
                    OutstandingBalance = dto.OutstandingBalance,
                    LastPayment = dto.LastPaymentAmount ?? 0m,
                    LastPaymentDate = dto.LastPaymentDate,
                    LastSyncedAt = dto.LastSyncedUtc,
                    DaySeries = dto.DaySeries,
                    WeekSeries = dto.WeekSeries,
                    MonthSeries = dto.MonthSeries,
                    YearSeries = dto.YearSeries
                };

                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EndUser Dashboard from backend API.");
                ViewBag.ApiError = "Unable to connect to the Backend API. Ensure MDMS.API is running.";
                return View(new EndUserDashboardViewModel());
            }
        }

        public async Task<IActionResult> Bills(
            int? customerId = null,
            string? status = null,
            string? search = null,
            string? sortBy = null,
            string? sortDir = null,
            int page = 1,
            int pageSize = 10,
            CancellationToken ct = default)
        {
            ViewBag.SelectedStatus = status;
            ViewBag.Search = search;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;
            ViewBag.CustomerId = customerId;

            try
            {
                var bills = await _apiClient.GetBillsAsync(customerId, status, page, pageSize, search, sortBy, sortDir, ct)
                    ?? new PagedResultDto<BillSummaryDto>(Array.Empty<BillSummaryDto>(), 0, page, pageSize);
                return View(bills);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Bills from backend API.");
                ViewBag.ApiError = "Unable to load bills from the Backend API.";
                return View(new PagedResultDto<BillSummaryDto>(Array.Empty<BillSummaryDto>(), 0, page, pageSize));
            }
        }

        [HttpGet]
        public async Task<IActionResult> DownloadBillPdf(int id, CancellationToken ct = default)
        {
            try
            {
                var file = await _apiClient.DownloadBillPdfAsync(id, ct);
                if (file is null)
                {
                    TempData["ErrorMessage"] = $"Bill #{id} PDF was not found.";
                    return RedirectToAction(nameof(Bills));
                }
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to download Bill #{BillId} PDF.", id);
                TempData["ErrorMessage"] = "Unable to download bill PDF.";
                return RedirectToAction(nameof(Bills));
            }
        }

        [HttpGet]
        public async Task<IActionResult> DownloadPaymentReceipt(int id, int? transactionId = null, CancellationToken ct = default)
        {
            try
            {
                var file = await _apiClient.DownloadPaymentReceiptPdfAsync(id, transactionId, ct);
                if (file is null)
                {
                    TempData["ErrorMessage"] = $"Payment receipt for Bill #{id} was not found.";
                    return RedirectToAction(nameof(BillDetails), new { id });
                }
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to download payment receipt for Bill #{BillId}.", id);
                TempData["ErrorMessage"] = "Unable to download payment receipt PDF.";
                return RedirectToAction(nameof(BillDetails), new { id });
            }
        }

        public async Task<IActionResult> BillDetails(
            int? id = null,
            int page = 1,
            int pageSize = 10,
            CancellationToken ct = default)
        {
            try
            {
                int billId;
                if (id.HasValue && id.Value > 0)
                {
                    billId = id.Value;
                }
                else
                {
                    var latest = await _apiClient.GetBillsAsync(page: 1, pageSize: 1, ct: ct);
                    var firstBill = latest?.Items.FirstOrDefault();
                    if (firstBill is null)
                    {
                        ViewBag.ApiError = "No bills found.";
                        return View((BillDetailDto?)null);
                    }
                    billId = firstBill.Id;
                }

                var detail = await _apiClient.GetBillByIdAsync(billId, ct);
                if (detail is null)
                {
                    ViewBag.ApiError = $"Bill #{billId} was not found.";
                }
                else
                {
                    var totalCount = detail.Days.Count;
                    var safeSize = Math.Clamp(pageSize, 5, 50);
                    var totalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / safeSize));
                    var safePage = Math.Clamp(page, 1, totalPages);
                    ViewBag.Page = safePage;
                    ViewBag.PageSize = safeSize;
                    ViewBag.TotalCount = totalCount;
                    ViewBag.TotalPages = totalPages;
                    ViewBag.PagedDays = detail.Days
                        .Skip((safePage - 1) * safeSize)
                        .Take(safeSize)
                        .ToList();
                }

                return View(detail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load BillDetails from backend API.");
                ViewBag.ApiError = "Unable to load bill details from the Backend API.";
                return View((BillDetailDto?)null);
            }
        }

        [HttpGet]
        public async Task<IActionResult> PayBill(int id, CancellationToken ct = default)
        {
            try
            {
                var detail = await _apiClient.GetBillByIdAsync(id, ct);
                if (detail is null)
                {
                    TempData["ErrorMessage"] = $"Bill #{id} was not found.";
                    return RedirectToAction(nameof(Bills));
                }

                if (string.Equals(detail.Status, "Paid", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["SuccessMessage"] = $"Bill #{id} is already paid.";
                    return RedirectToAction(nameof(BillDetails), new { id });
                }

                return View(detail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load PayBill page for Bill #{BillId}.", id);
                TempData["ErrorMessage"] = "Unable to load payment page from the Backend API.";
                return RedirectToAction(nameof(Bills));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayBillMock(
            int billId,
            string methodLabel = "UPI",
            bool simulateFailure = false,
            string? returnTo = null,
            CancellationToken ct = default)
        {
            var result = await _apiClient.ProcessMockPaymentAsync(billId, methodLabel, simulateFailure, ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "Payment could not be processed.";
            }
            else if (string.Equals(result.Data.Status, "Succeeded", StringComparison.OrdinalIgnoreCase))
            {
                TempData["SuccessMessage"] = $"Payment succeeded! Ref: {result.Data.ReferenceNumber} (₹{result.Data.Amount:N2} via {result.Data.MethodLabel}).";
            }
            else
            {
                TempData["ErrorMessage"] = $"Payment failed (Ref: {result.Data.ReferenceNumber}): {result.Data.FailureReason ?? "Transaction declined."}";
            }

            if (string.Equals(returnTo, "Bills", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction(nameof(Bills));
            }

            return RedirectToAction(nameof(BillDetails), new { id = billId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRazorpayOrder(int billId, CancellationToken ct = default)
        {
            var result = await _apiClient.CreateRazorpayOrderAsync(billId, ct);
            if (!result.Success || result.Data is null)
            {
                return BadRequest(new { message = result.ErrorMessage ?? "Unable to create Razorpay order." });
            }

            return Json(result.Data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyRazorpayPayment(
            int billId,
            string razorpayOrderId,
            string razorpayPaymentId,
            string razorpaySignature,
            CancellationToken ct = default)
        {
            var result = await _apiClient.VerifyRazorpayPaymentAsync(
                billId, razorpayOrderId, razorpayPaymentId, razorpaySignature, ct);

            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "Razorpay payment verification failed.";
            }
            else
            {
                TempData["SuccessMessage"] = $"Razorpay payment succeeded! Ref: {result.Data.ReferenceNumber} (₹{result.Data.Amount:N2}).";
            }

            return RedirectToAction(nameof(BillDetails), new { id = billId });
        }

        public async Task<IActionResult> MeterData(
            int? meterId = null,
            string range = "Week",
            DateTime? startDate = null,
            DateTime? endDate = null,
            int page = 1,
            int pageSize = 15,
            CancellationToken ct = default)
        {
            ViewBag.Range = range;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            try
            {
                int resolvedMeterId;
                if (meterId.HasValue && meterId.Value > 0)
                {
                    resolvedMeterId = meterId.Value;
                }
                else
                {
                    var dashboard = await _apiClient.GetEndUserDashboardAsync(ct: ct);
                    resolvedMeterId = dashboard?.SourceMeterId ?? 1;
                }

                var data = await _apiClient.GetMeterReadingsAsync(resolvedMeterId, range, startDate, endDate, ct);
                if (data is null)
                {
                    ViewBag.ApiError = $"Meter #{resolvedMeterId} was not found.";
                }
                else
                {
                    var totalCount = data.Readings.Count;
                    var safeSize = Math.Clamp(pageSize, 5, 50);
                    var totalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / safeSize));
                    var safePage = Math.Clamp(page, 1, totalPages);
                    ViewBag.Page = safePage;
                    ViewBag.PageSize = safeSize;
                    ViewBag.TotalCount = totalCount;
                    ViewBag.TotalPages = totalPages;
                    ViewBag.PagedReadings = data.Readings
                        .Skip((safePage - 1) * safeSize)
                        .Take(safeSize)
                        .ToList();
                }

                return View(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load MeterData from backend API.");
                ViewBag.ApiError = "Unable to load meter readings from the Backend API.";
                return View((MeterReadingsResponseDto?)null);
            }
        }

        public async Task<IActionResult> Notifications(
            int? userId = null,
            bool unreadOnly = false,
            CancellationToken ct = default)
        {
            ViewBag.UnreadOnly = unreadOnly;

            try
            {
                var items = await _apiClient.GetNotificationsAsync(userId, unreadOnly, ct)
                    ?? Array.Empty<NotificationDto>();
                var alertsPage = await _apiClient.GetAlertsAsync(page: 1, pageSize: 20, ct: ct);
                ViewBag.MeterAlerts = alertsPage?.Items ?? Array.Empty<AlertDto>();
                return View(items);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Notifications from backend API.");
                ViewBag.ApiError = "Unable to load notifications from the Backend API.";
                ViewBag.MeterAlerts = Array.Empty<AlertDto>();
                return View(Array.Empty<NotificationDto>());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNotificationRead(int id, bool unreadOnly = false, CancellationToken ct = default)
        {
            var result = await _apiClient.MarkNotificationReadAsync(id, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to mark notification as read.";
            }
            else
            {
                TempData["SuccessMessage"] = "Notification marked as read.";
            }
            return RedirectToAction(nameof(Notifications), new { unreadOnly });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllNotificationsRead(bool unreadOnly = false, CancellationToken ct = default)
        {
            var result = await _apiClient.MarkAllNotificationsReadAsync(ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to mark notifications as read.";
            }
            else
            {
                TempData["SuccessMessage"] = "All notifications marked as read.";
            }
            return RedirectToAction(nameof(Notifications), new { unreadOnly });
        }

        public IActionResult Profile() => Redirect("/profile");
    }
}

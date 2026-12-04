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
            int page = 1,
            int pageSize = 10,
            CancellationToken ct = default)
        {
            ViewBag.SelectedStatus = status;
            ViewBag.CustomerId = customerId;

            try
            {
                var bills = await _apiClient.GetBillsAsync(customerId, status, page, pageSize, ct)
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

        public async Task<IActionResult> BillDetails(int? id = null, CancellationToken ct = default)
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

                return View(detail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load BillDetails from backend API.");
                ViewBag.ApiError = "Unable to load bill details from the Backend API.";
                return View((BillDetailDto?)null);
            }
        }

        public async Task<IActionResult> MeterData(
            int? meterId = null,
            string range = "Week",
            DateTime? startDate = null,
            DateTime? endDate = null,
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
                return View(items);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Notifications from backend API.");
                ViewBag.ApiError = "Unable to load notifications from the Backend API.";
                return View(Array.Empty<NotificationDto>());
            }
        }

        public async Task<IActionResult> Profile(int? userId = null, CancellationToken ct = default)
        {
            try
            {
                var profile = await _apiClient.GetProfileAsync(userId, ct);
                if (profile is null)
                {
                    ViewBag.ApiError = "User profile was not found.";
                }
                return View(profile);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Profile from backend API.");
                ViewBag.ApiError = "Unable to load profile from the Backend API.";
                return View((UserProfileDto?)null);
            }
        }
    }
}

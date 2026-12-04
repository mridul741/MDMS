using MDMS.Frontend.Models;
using MDMS.Frontend.Services.ApiClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers
{
    [Authorize(Roles = "ZoneAdmin")]
    public class ZoneAdminController : Controller
    {
        private readonly IMdmsApiClient _apiClient;
        private readonly ILogger<ZoneAdminController> _logger;

        public ZoneAdminController(IMdmsApiClient apiClient, ILogger<ZoneAdminController> logger)
        {
            _apiClient = apiClient;
            _logger = logger;
        }

        public IActionResult Index() => RedirectToAction(nameof(Dashboard));

        public async Task<IActionResult> Dashboard(int? zoneId = null, CancellationToken ct = default)
        {
            try
            {
                var data = await _apiClient.GetZoneDashboardAsync(zoneId, ct);
                if (data is null)
                {
                    ViewBag.ApiError = "Zone dashboard data was not found.";
                }
                return View(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load ZoneAdmin Dashboard.");
                ViewBag.ApiError = "Unable to connect to the Backend API. Ensure MDMS.API is running.";
                return View((ZoneDashboardDto?)null);
            }
        }

        public async Task<IActionResult> Meters(
            int? zoneId = null,
            string? search = null,
            string? status = null,
            int page = 1,
            int pageSize = 10,
            CancellationToken ct = default)
        {
            ViewBag.ZoneId = zoneId;
            ViewBag.Search = search;
            ViewBag.Status = status;

            try
            {
                var data = await _apiClient.GetMetersAsync("zone", zoneId, search, status, page, pageSize, ct);
                return View(data?.Meters ?? new PagedResultDto<MeterListItemDto>(Array.Empty<MeterListItemDto>(), 0, page, pageSize));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load ZoneAdmin Meters.");
                ViewBag.ApiError = "Unable to load meters from the Backend API.";
                return View(new PagedResultDto<MeterListItemDto>(Array.Empty<MeterListItemDto>(), 0, page, pageSize));
            }
        }

        public async Task<IActionResult> MeterDetails(int? id = null, CancellationToken ct = default)
        {
            try
            {
                int resolvedId;
                if (id.HasValue && id.Value > 0)
                {
                    resolvedId = id.Value;
                }
                else
                {
                    var list = await _apiClient.GetMetersAsync("zone", page: 1, pageSize: 1, ct: ct);
                    var first = list?.Meters.Items.FirstOrDefault();
                    if (first is null)
                    {
                        ViewBag.ApiError = "No meters found in this zone.";
                        return View((MeterDetailDto?)null);
                    }
                    resolvedId = first.Id;
                }

                var detail = await _apiClient.GetMeterByIdAsync(resolvedId, ct);
                if (detail is null)
                {
                    ViewBag.ApiError = $"Meter #{resolvedId} was not found.";
                }
                return View(detail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load ZoneAdmin MeterDetails.");
                ViewBag.ApiError = "Unable to load meter details from the Backend API.";
                return View((MeterDetailDto?)null);
            }
        }

        public async Task<IActionResult> Users(
            int? zoneId = null,
            string? search = null,
            int page = 1,
            int pageSize = 10,
            CancellationToken ct = default)
        {
            ViewBag.ZoneId = zoneId;
            ViewBag.Search = search;

            try
            {
                var customers = await _apiClient.GetCustomersAsync(zoneId, search, page, pageSize, ct)
                    ?? new PagedResultDto<CustomerListItemDto>(Array.Empty<CustomerListItemDto>(), 0, page, pageSize);
                return View(customers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load ZoneAdmin Users.");
                ViewBag.ApiError = "Unable to load customers from the Backend API.";
                return View(new PagedResultDto<CustomerListItemDto>(Array.Empty<CustomerListItemDto>(), 0, page, pageSize));
            }
        }

        public async Task<IActionResult> CustomerDetails(int? id = null, CancellationToken ct = default)
        {
            try
            {
                int resolvedId;
                if (id.HasValue && id.Value > 0)
                {
                    resolvedId = id.Value;
                }
                else
                {
                    var list = await _apiClient.GetCustomersAsync(page: 1, pageSize: 1, ct: ct);
                    var first = list?.Items.FirstOrDefault();
                    if (first is null)
                    {
                        ViewBag.ApiError = "No customers found in this zone.";
                        return View((CustomerDetailDto?)null);
                    }
                    resolvedId = first.Id;
                }

                var detail = await _apiClient.GetCustomerByIdAsync(resolvedId, ct);
                if (detail is null)
                {
                    ViewBag.ApiError = $"Customer #{resolvedId} was not found.";
                }
                return View(detail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load ZoneAdmin CustomerDetails.");
                ViewBag.ApiError = "Unable to load customer details from the Backend API.";
                return View((CustomerDetailDto?)null);
            }
        }

        public async Task<IActionResult> Reports(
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
                var meters = await _apiClient.GetMetersAsync("zone", page: 1, pageSize: 50, ct: ct);
                ViewBag.Meters = meters?.Meters.Items ?? Array.Empty<MeterListItemDto>();

                var selectedMeterId = meterId ?? meters?.Meters.Items.FirstOrDefault()?.Id;
                if (!selectedMeterId.HasValue)
                {
                    return View((MeterReadingsResponseDto?)null);
                }

                var readings = await _apiClient.GetMeterReadingsAsync(selectedMeterId.Value, range, startDate, endDate, ct);
                return View(readings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load ZoneAdmin Reports.");
                ViewBag.ApiError = "Unable to load report data from the Backend API.";
                ViewBag.Meters = Array.Empty<MeterListItemDto>();
                return View((MeterReadingsResponseDto?)null);
            }
        }

        public async Task<IActionResult> Alerts(
            int? zoneId = null,
            string? severity = null,
            string? status = null,
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default)
        {
            ViewBag.ZoneId = zoneId;
            ViewBag.Severity = severity;
            ViewBag.Status = status;

            try
            {
                var alerts = await _apiClient.GetAlertsAsync("zone", zoneId, severity, status, page, pageSize, ct)
                    ?? new PagedResultDto<AlertDto>(Array.Empty<AlertDto>(), 0, page, pageSize);
                return View(alerts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load ZoneAdmin Alerts.");
                ViewBag.ApiError = "Unable to load alerts from the Backend API.";
                return View(new PagedResultDto<AlertDto>(Array.Empty<AlertDto>(), 0, page, pageSize));
            }
        }

        public async Task<IActionResult> Settings(int? zoneId = null, CancellationToken ct = default)
        {
            try
            {
                var settings = await _apiClient.GetZoneSettingsAsync(zoneId, ct);
                if (settings is null)
                {
                    ViewBag.ApiError = "Zone settings were not found.";
                }
                return View(settings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load ZoneAdmin Settings.");
                ViewBag.ApiError = "Unable to load zone settings from the Backend API.";
                return View((ZoneSettingDto?)null);
            }
        }
    }
}

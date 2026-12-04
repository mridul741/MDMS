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
                var customers = await _apiClient.GetCustomersAsync(zoneId, null, 1, 100, ct);
                ViewBag.Customers = customers?.Items ?? Array.Empty<CustomerListItemDto>();
                var claimZone = int.TryParse(User.FindFirst("ZoneId")?.Value, out var zId) ? zId : (int?)null;
                ViewBag.CurrentZoneId = zoneId ?? claimZone ?? data?.Meters.Items.FirstOrDefault()?.ZoneId ?? 1;
                return View(data?.Meters ?? new PagedResultDto<MeterListItemDto>(Array.Empty<MeterListItemDto>(), 0, page, pageSize));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load ZoneAdmin Meters.");
                ViewBag.ApiError = "Unable to load meters from the Backend API.";
                ViewBag.Customers = Array.Empty<CustomerListItemDto>();
                ViewBag.CurrentZoneId = zoneId ?? 1;
                return View(new PagedResultDto<MeterListItemDto>(Array.Empty<MeterListItemDto>(), 0, page, pageSize));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMeter(CreateMeterModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = CollectModelErrors();
                return RedirectToAction(nameof(Meters));
            }

            var result = await _apiClient.CreateMeterAsync(model, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to create meter.");
                return RedirectToAction(nameof(Meters));
            }

            TempData["SuccessMessage"] = $"Meter '{result.Data?.MeterNumber ?? model.MeterNumber}' created successfully.";
            return RedirectToAction(nameof(Meters));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateMeter(UpdateMeterModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = CollectModelErrors();
                return RedirectToAction(nameof(Meters));
            }

            var result = await _apiClient.UpdateMeterAsync(model.Id, model, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to update meter.");
                return RedirectToAction(nameof(Meters));
            }

            TempData["SuccessMessage"] = $"Meter '{result.Data?.MeterNumber}' updated successfully.";
            return RedirectToAction(nameof(Meters));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateMeterStatus(int id, string status, CancellationToken ct = default)
        {
            var result = await _apiClient.UpdateMeterStatusAsync(id, status, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to update meter status.");
                return RedirectToAction(nameof(Meters));
            }

            TempData["SuccessMessage"] = result.Data?.Message ?? $"Meter status changed to {status}.";
            return RedirectToAction(nameof(Meters));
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCustomer(CreateCustomerModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = CollectModelErrors();
                return RedirectToAction(nameof(Users));
            }

            var result = await _apiClient.CreateCustomerAsync(model, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to create customer.");
                return RedirectToAction(nameof(Users));
            }

            TempData["SuccessMessage"] = $"Customer '{result.Data?.Name ?? model.Name}' created successfully.";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCustomer(UpdateCustomerModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = CollectModelErrors();
                return RedirectToAction(nameof(Users));
            }

            var result = await _apiClient.UpdateCustomerAsync(model.Id, model, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to update customer.");
                return RedirectToAction(nameof(Users));
            }

            TempData["SuccessMessage"] = $"Customer '{result.Data?.Name ?? model.Name}' updated successfully.";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCustomerStatus(int id, string status, CancellationToken ct = default)
        {
            var result = await _apiClient.UpdateCustomerStatusAsync(id, status, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to update customer status.");
                return RedirectToAction(nameof(Users));
            }

            TempData["SuccessMessage"] = result.Data?.Message ?? $"Customer status changed to {status}.";
            return RedirectToAction(nameof(Users));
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

        [HttpGet]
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Settings(UpdateZoneSettingModel model, string? zoneName, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                return View(ToZoneSettingDto(model, zoneName));
            }

            var result = await _apiClient.UpdateZoneSettingsAsync(model, ct);
            if (!result.Success)
            {
                ApplyWriteErrors(result);
                return View(ToZoneSettingDto(model, zoneName));
            }

            TempData["SuccessMessage"] = "Zone settings saved successfully.";
            return RedirectToAction(nameof(Settings));
        }

        private static ZoneSettingDto ToZoneSettingDto(UpdateZoneSettingModel m, string? zoneName) => new(
            m.ZoneId ?? 0,
            zoneName ?? "Zone",
            m.HighConsumptionThreshold,
            m.LowConsumptionThreshold,
            m.AbnormalReadingFrequencyHours,
            m.InactiveMeterDurationDays,
            m.EmailEnabled,
            m.SmsEnabled);

        private string CollectModelErrors()
            => string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));

        private static string FormatWriteError<T>(ApiWriteResult<T> result, string fallback)
        {
            if (result.ValidationErrors is { Count: > 0 })
            {
                return string.Join(" ", result.ValidationErrors.Values.SelectMany(v => v));
            }
            return result.ErrorMessage ?? fallback;
        }

        private void ApplyWriteErrors<T>(ApiWriteResult<T> result)
        {
            if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage);
            }
            if (result.ValidationErrors is null) return;
            foreach (var kvp in result.ValidationErrors)
            {
                foreach (var err in kvp.Value)
                {
                    ModelState.AddModelError(kvp.Key, err);
                }
            }
        }
    }
}

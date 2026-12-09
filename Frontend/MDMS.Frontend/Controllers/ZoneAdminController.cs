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
            string? sortBy = null,
            string? sortDir = null,
            int page = 1,
            int pageSize = 10,
            CancellationToken ct = default)
        {
            ViewBag.ZoneId = zoneId;
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;

            try
            {
                var data = await _apiClient.GetMetersAsync("zone", zoneId, search, status, page, pageSize, sortBy, sortDir, ct);
                var customers = await _apiClient.GetCustomersAsync(zoneId, null, 1, 100, ct: ct);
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

        [HttpGet]
        public async Task<IActionResult> ExportMetersCsv(
            int? zoneId = null,
            string? search = null,
            string? status = null,
            CancellationToken ct = default)
        {
            var file = await _apiClient.ExportMetersCsvAsync(zoneId, search, status, ct);
            if (file is null)
            {
                TempData["ErrorMessage"] = "No meter export data available.";
                return RedirectToAction(nameof(Meters), new { zoneId, search, status });
            }
            return File(file.Content, file.ContentType, file.FileName);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDeactivateMeters(List<int> ids, string? search = null, string? status = null, CancellationToken ct = default)
        {
            if (ids is null || ids.Count == 0)
            {
                TempData["ErrorMessage"] = "Select at least one meter to deactivate.";
                return RedirectToAction(nameof(Meters), new { search, status });
            }

            var result = await _apiClient.BulkDeactivateMetersAsync(ids, ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Bulk deactivation failed.");
                return RedirectToAction(nameof(Meters), new { search, status });
            }

            TempData["BulkOutcomeJson"] = System.Text.Json.JsonSerializer.Serialize(result.Data);
            TempData["SuccessMessage"] = $"Bulk deactivate completed: {result.Data.SucceededCount} succeeded, {result.Data.FailedCount} failed.";
            return RedirectToAction(nameof(Meters), new { search, status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitBulkCommand(List<int> meterIds, string commandType, string? search = null, string? status = null, CancellationToken ct = default)
        {
            if (meterIds is null || meterIds.Count == 0)
            {
                TempData["ErrorMessage"] = "Select at least one meter to run a bulk command.";
                return RedirectToAction(nameof(Meters), new { search, status });
            }

            if (string.IsNullOrWhiteSpace(commandType))
            {
                TempData["ErrorMessage"] = "Please select a command type.";
                return RedirectToAction(nameof(Meters), new { search, status });
            }

            var result = await _apiClient.SubmitBulkMeterCommandAsync(meterIds, commandType, ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Bulk command submission failed.");
                return RedirectToAction(nameof(Meters), new { search, status });
            }

            TempData["SuccessMessage"] = $"Bulk command #{result.Data.RequestId} ({result.Data.CommandType}) queued for {result.Data.TotalCommands} meter(s).";
            return RedirectToAction(nameof(BulkCommandStatus), new { requestId = result.Data.RequestId });
        }

        [HttpGet]
        public async Task<IActionResult> BulkCommandStatus(int requestId, CancellationToken ct = default)
        {
            try
            {
                var summary = await _apiClient.GetBulkCommandSummaryAsync(requestId, ct);
                if (summary is null)
                {
                    TempData["ErrorMessage"] = $"Bulk command request #{requestId} was not found.";
                    return RedirectToAction(nameof(Meters));
                }

                var commands = await _apiClient.GetBulkCommandItemsAsync(requestId, ct) ?? Array.Empty<MeterCommandItemDto>();
                return View("~/Views/Shared/BulkCommandStatus.cshtml", new BulkCommandStatusViewModel(summary, commands, "ZoneAdmin"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load bulk command status for request {RequestId}.", requestId);
                TempData["ErrorMessage"] = "Unable to load bulk command status from the Backend API.";
                return RedirectToAction(nameof(Meters));
            }
        }

        [HttpGet]
        public async Task<IActionResult> BulkCommandStatusJson(int requestId, CancellationToken ct = default)
        {
            try
            {
                var summary = await _apiClient.GetBulkCommandSummaryAsync(requestId, ct);
                if (summary is null)
                {
                    return NotFound(new { message = $"Bulk command request #{requestId} was not found." });
                }

                var commands = await _apiClient.GetBulkCommandItemsAsync(requestId, ct) ?? Array.Empty<MeterCommandItemDto>();
                return Json(new { summary, commands });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to refresh bulk command status for request {RequestId}.", requestId);
                return StatusCode(502, new { message = "Unable to refresh bulk command status from Backend API." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateBill(int meterId, string billingMonth, string? search = null, string? status = null, CancellationToken ct = default)
        {
            if (meterId <= 0 || !DateTime.TryParse($"{billingMonth}-01", out var parsedMonth))
            {
                TempData["ErrorMessage"] = "Select a valid meter and billing month (YYYY-MM).";
                return RedirectToAction(nameof(Meters), new { search, status });
            }

            var result = await _apiClient.GenerateBillAsync(meterId, DateTime.SpecifyKind(parsedMonth, DateTimeKind.Utc), ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Bill generation failed.");
                return RedirectToAction(nameof(Meters), new { search, status });
            }

            TempData["SuccessMessage"] = $"Generated bill #{result.Data.Id} for {result.Data.MeterNumber} ({result.Data.BillingMonth:MMM yyyy}): {result.Data.ConsumptionKwh:N2} kWh = ₹{result.Data.TotalAmount:N2}.";
            return RedirectToAction(nameof(Meters), new { search, status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportMetersPreview(IFormFile csvFile, CancellationToken ct = default)
        {
            if (csvFile is null || csvFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Please select a CSV file to preview.";
                return RedirectToAction(nameof(Meters));
            }

            await using var stream = csvFile.OpenReadStream();
            var result = await _apiClient.PreviewMetersCsvAsync(stream, csvFile.FileName, ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to preview meter CSV.");
                return RedirectToAction(nameof(Meters));
            }

            TempData["CsvPreviewJson"] = System.Text.Json.JsonSerializer.Serialize(result.Data);
            return RedirectToAction(nameof(Meters));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CommitMetersImport(int importJobId, CancellationToken ct = default)
        {
            var result = await _apiClient.CommitMetersCsvAsync(importJobId, ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to commit meter import.");
                return RedirectToAction(nameof(Meters));
            }

            TempData["SuccessMessage"] = result.Data.Message;
            return RedirectToAction(nameof(Meters));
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
            string? status = null,
            string? sortBy = null,
            string? sortDir = null,
            int page = 1,
            int pageSize = 10,
            CancellationToken ct = default)
        {
            ViewBag.ZoneId = zoneId;
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;

            try
            {
                var customers = await _apiClient.GetCustomersAsync(zoneId, search, page, pageSize, status, sortBy, sortDir, ct)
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

        [HttpGet]
        public async Task<IActionResult> ExportCustomersCsv(
            int? zoneId = null,
            string? search = null,
            string? status = null,
            CancellationToken ct = default)
        {
            var file = await _apiClient.ExportCustomersCsvAsync(zoneId, search, status, ct);
            if (file is null)
            {
                TempData["ErrorMessage"] = "No customer export data available.";
                return RedirectToAction(nameof(Users), new { zoneId, search, status });
            }
            return File(file.Content, file.ContentType, file.FileName);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkDeactivateCustomers(List<int> ids, string? search = null, string? status = null, CancellationToken ct = default)
        {
            if (ids is null || ids.Count == 0)
            {
                TempData["ErrorMessage"] = "Select at least one customer to deactivate.";
                return RedirectToAction(nameof(Users), new { search, status });
            }

            var result = await _apiClient.BulkDeactivateCustomersAsync(ids, ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Bulk deactivation failed.");
                return RedirectToAction(nameof(Users), new { search, status });
            }

            TempData["BulkOutcomeJson"] = System.Text.Json.JsonSerializer.Serialize(result.Data);
            TempData["SuccessMessage"] = $"Bulk deactivate completed: {result.Data.SucceededCount} succeeded, {result.Data.FailedCount} failed.";
            return RedirectToAction(nameof(Users), new { search, status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportCustomersPreview(IFormFile csvFile, CancellationToken ct = default)
        {
            if (csvFile is null || csvFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Please select a CSV file to preview.";
                return RedirectToAction(nameof(Users));
            }

            await using var stream = csvFile.OpenReadStream();
            var result = await _apiClient.PreviewCustomersCsvAsync(stream, csvFile.FileName, ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to preview customer CSV.");
                return RedirectToAction(nameof(Users));
            }

            TempData["CsvPreviewJson"] = System.Text.Json.JsonSerializer.Serialize(result.Data);
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CommitCustomersImport(int importJobId, CancellationToken ct = default)
        {
            var result = await _apiClient.CommitCustomersCsvAsync(importJobId, ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to commit customer import.");
                return RedirectToAction(nameof(Users));
            }

            TempData["SuccessMessage"] = result.Data.Message;
            return RedirectToAction(nameof(Users));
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
            int page = 1,
            int pageSize = 10,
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
                ViewBag.SelectedMeterId = selectedMeterId;
                ViewBag.ConsumptionReport = await _apiClient.GetConsumptionReportAsync(null, selectedMeterId, range, startDate, endDate, ct);
                if (!selectedMeterId.HasValue)
                {
                    return View((MeterReadingsResponseDto?)null);
                }

                var readings = await _apiClient.GetMeterReadingsAsync(selectedMeterId.Value, range, startDate, endDate, ct);
                if (readings is not null)
                {
                    var totalCount = readings.Readings.Count;
                    var safeSize = Math.Clamp(pageSize, 5, 50);
                    var totalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / safeSize));
                    var safePage = Math.Clamp(page, 1, totalPages);
                    ViewBag.Page = safePage;
                    ViewBag.PageSize = safeSize;
                    ViewBag.TotalCount = totalCount;
                    ViewBag.TotalPages = totalPages;
                    ViewBag.PagedReadings = readings.Readings
                        .Skip((safePage - 1) * safeSize)
                        .Take(safeSize)
                        .ToList();
                }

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
            string? search = null,
            string? sortBy = null,
            string? sortDir = null,
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default)
        {
            ViewBag.ZoneId = zoneId;
            ViewBag.Severity = severity;
            ViewBag.Status = status;
            ViewBag.Search = search;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;

            try
            {
                var alerts = await _apiClient.GetAlertsAsync("zone", zoneId, severity, status, page, pageSize, search, sortBy, sortDir, ct)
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

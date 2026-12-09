using MDMS.Frontend.Models;
using MDMS.Frontend.Services.ApiClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers
{
    [Authorize(Roles = "EnterpriseAdmin")]
    public class EnterpriseAdminController : Controller
    {
        private readonly IMdmsApiClient _apiClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<EnterpriseAdminController> _logger;

        public EnterpriseAdminController(
            IMdmsApiClient apiClient,
            IConfiguration configuration,
            ILogger<EnterpriseAdminController> logger)
        {
            _apiClient = apiClient;
            _configuration = configuration;
            _logger = logger;
        }

        public IActionResult Index() => RedirectToAction(nameof(Dashboard));

        public async Task<IActionResult> Dashboard(CancellationToken ct = default)
        {
            ViewBag.GoogleMapsApiKey = _configuration["Maps:GoogleMapsApiKey"] ?? string.Empty;
            try
            {
                var data = await _apiClient.GetEnterpriseDashboardAsync(ct);
                ViewBag.MapMarkers = await _apiClient.GetZoneMapAsync(ct) ?? Array.Empty<ZoneMapMarkerDto>();
                return View(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EnterpriseAdmin Dashboard.");
                ViewBag.ApiError = "Unable to connect to the Backend API. Ensure MDMS.API is running.";
                ViewBag.MapMarkers = Array.Empty<ZoneMapMarkerDto>();
                return View((EnterpriseDashboardDto?)null);
            }
        }

        public async Task<IActionResult> Zones(
            string? search = null,
            string? status = null,
            string? sortBy = null,
            string? sortDir = null,
            CancellationToken ct = default)
        {
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;
            ViewBag.GoogleMapsApiKey = _configuration["Maps:GoogleMapsApiKey"] ?? string.Empty;

            try
            {
                var zones = await _apiClient.GetZonesAsync(search, status, sortBy, sortDir, ct) ?? Array.Empty<ZoneSummaryDto>();
                var users = await _apiClient.GetUsersAsync(ct: ct);
                ViewBag.AdminUsers = users?.Admins ?? Array.Empty<EnterpriseUserItemDto>();
                return View(zones);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EnterpriseAdmin Zones.");
                ViewBag.ApiError = "Unable to load zones from the Backend API.";
                ViewBag.AdminUsers = Array.Empty<EnterpriseUserItemDto>();
                return View(Array.Empty<ZoneSummaryDto>());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateZone(CreateZoneModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = CollectModelErrors();
                return RedirectToAction(nameof(Zones));
            }

            var result = await _apiClient.CreateZoneAsync(model, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to create zone.");
                return RedirectToAction(nameof(Zones));
            }

            TempData["SuccessMessage"] = $"Zone '{result.Data?.Name ?? model.Name}' created successfully.";
            return RedirectToAction(nameof(Zones));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateZone(UpdateZoneModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = CollectModelErrors();
                return RedirectToAction(nameof(Zones));
            }

            var result = await _apiClient.UpdateZoneAsync(model.Id, model, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to update zone.");
                return RedirectToAction(nameof(Zones));
            }

            TempData["SuccessMessage"] = $"Zone '{result.Data?.Name ?? model.Name}' updated successfully.";
            return RedirectToAction(nameof(Zones));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateZoneStatus(int id, string status, CancellationToken ct = default)
        {
            var result = await _apiClient.UpdateZoneStatusAsync(id, status, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to update zone status.");
                return RedirectToAction(nameof(Zones));
            }

            TempData["SuccessMessage"] = result.Data?.Message ?? $"Zone status changed to {status}.";
            return RedirectToAction(nameof(Zones));
        }

        public async Task<IActionResult> ZoneDetails(int? id = null, CancellationToken ct = default)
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
                    var zones = await _apiClient.GetZonesAsync(ct: ct);
                    var first = zones?.FirstOrDefault();
                    if (first is null)
                    {
                        ViewBag.ApiError = "No zones found.";
                        return View((ZoneDetailDto?)null);
                    }
                    resolvedId = first.Id;
                }

                var detail = await _apiClient.GetZoneByIdAsync(resolvedId, ct);
                if (detail is null)
                {
                    ViewBag.ApiError = $"Zone #{resolvedId} was not found.";
                }
                return View(detail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EnterpriseAdmin ZoneDetails.");
                ViewBag.ApiError = "Unable to load zone details from the Backend API.";
                return View((ZoneDetailDto?)null);
            }
        }

        public async Task<IActionResult> Meters(
            int? zoneId = null,
            string? search = null,
            string? status = null,
            string? sortBy = null,
            string? sortDir = null,
            int page = 1,
            int pageSize = 15,
            CancellationToken ct = default)
        {
            ViewBag.ZoneId = zoneId;
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;
            ViewBag.GoogleMapsApiKey = _configuration["Maps:GoogleMapsApiKey"] ?? string.Empty;

            try
            {
                ViewBag.Zones = await _apiClient.GetZonesAsync(ct: ct) ?? Array.Empty<ZoneSummaryDto>();
                var data = await _apiClient.GetMetersAsync(null, zoneId, search, status, page, pageSize, sortBy, sortDir, ct);
                return View(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EnterpriseAdmin Meters.");
                ViewBag.ApiError = "Unable to load meters from the Backend API.";
                ViewBag.Zones = Array.Empty<ZoneSummaryDto>();
                return View((MetersListResponseDto?)null);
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
        public async Task<IActionResult> BulkDeactivateMeters(List<int> ids, int? zoneId = null, string? search = null, string? status = null, CancellationToken ct = default)
        {
            if (ids is null || ids.Count == 0)
            {
                TempData["ErrorMessage"] = "Select at least one meter to deactivate.";
                return RedirectToAction(nameof(Meters), new { zoneId, search, status });
            }

            var result = await _apiClient.BulkDeactivateMetersAsync(ids, ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Bulk deactivation failed.");
                return RedirectToAction(nameof(Meters), new { zoneId, search, status });
            }

            TempData["BulkOutcomeJson"] = System.Text.Json.JsonSerializer.Serialize(result.Data);
            TempData["SuccessMessage"] = $"Bulk deactivate completed: {result.Data.SucceededCount} succeeded, {result.Data.FailedCount} failed.";
            return RedirectToAction(nameof(Meters), new { zoneId, search, status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitBulkCommand(List<int> meterIds, string commandType, int? zoneId = null, string? search = null, string? status = null, CancellationToken ct = default)
        {
            if (meterIds is null || meterIds.Count == 0)
            {
                TempData["ErrorMessage"] = "Select at least one meter to run a bulk command.";
                return RedirectToAction(nameof(Meters), new { zoneId, search, status });
            }

            if (string.IsNullOrWhiteSpace(commandType))
            {
                TempData["ErrorMessage"] = "Please select a command type.";
                return RedirectToAction(nameof(Meters), new { zoneId, search, status });
            }

            var result = await _apiClient.SubmitBulkMeterCommandAsync(meterIds, commandType, ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Bulk command submission failed.");
                return RedirectToAction(nameof(Meters), new { zoneId, search, status });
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
                return View("~/Views/Shared/BulkCommandStatus.cshtml", new BulkCommandStatusViewModel(summary, commands, "EnterpriseAdmin"));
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
        public async Task<IActionResult> GenerateBill(int meterId, string billingMonth, int? zoneId = null, string? search = null, string? status = null, CancellationToken ct = default)
        {
            if (meterId <= 0 || !DateTime.TryParse($"{billingMonth}-01", out var parsedMonth))
            {
                TempData["ErrorMessage"] = "Select a valid meter and billing month (YYYY-MM).";
                return RedirectToAction(nameof(Meters), new { zoneId, search, status });
            }

            var result = await _apiClient.GenerateBillAsync(meterId, DateTime.SpecifyKind(parsedMonth, DateTimeKind.Utc), ct);
            if (!result.Success || result.Data is null)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Bill generation failed.");
                return RedirectToAction(nameof(Meters), new { zoneId, search, status });
            }

            TempData["SuccessMessage"] = $"Generated bill #{result.Data.Id} for {result.Data.MeterNumber} ({result.Data.BillingMonth:MMM yyyy}): {result.Data.ConsumptionKwh:N2} kWh = ₹{result.Data.TotalAmount:N2}.";
            return RedirectToAction(nameof(Meters), new { zoneId, search, status });
        }

        public async Task<IActionResult> Users(
            int? year = null,
            string? search = null,
            string? role = null,
            string? status = null,
            string? sortBy = null,
            string? sortDir = null,
            CancellationToken ct = default)
        {
            ViewBag.Search = search;
            ViewBag.RoleFilter = role;
            ViewBag.Status = status;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;

            try
            {
                var users = await _apiClient.GetUsersAsync(year, search, role, status, sortBy, sortDir, ct);
                ViewBag.Zones = await _apiClient.GetZonesAsync(ct: ct) ?? Array.Empty<ZoneSummaryDto>();
                return View(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EnterpriseAdmin Users.");
                ViewBag.ApiError = "Unable to load users from the Backend API.";
                ViewBag.Zones = Array.Empty<ZoneSummaryDto>();
                return View((EnterpriseUsersResponseDto?)null);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUser(UpdateUserModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = CollectModelErrors();
                return RedirectToAction(nameof(Users));
            }

            var result = await _apiClient.UpdateUserAsync(model.Id, model, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to update user.");
                return RedirectToAction(nameof(Users));
            }

            TempData["SuccessMessage"] = $"User '{result.Data?.Name ?? model.Name}' updated successfully.";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUserStatus(int id, string status, CancellationToken ct = default)
        {
            var result = await _apiClient.UpdateUserStatusAsync(id, status, ct);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = FormatWriteError(result, "Unable to update user status.");
                return RedirectToAction(nameof(Users));
            }

            TempData["SuccessMessage"] = result.Data?.Message ?? $"User status changed to {status}.";
            return RedirectToAction(nameof(Users));
        }

        public async Task<IActionResult> Reports(
            int? zoneId = null,
            string range = "Month",
            DateTime? startDate = null,
            DateTime? endDate = null,
            int page = 1,
            int pageSize = 10,
            CancellationToken ct = default)
        {
            ViewBag.ZoneId = zoneId;
            ViewBag.Range = range;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            try
            {
                var dashboard = await _apiClient.GetEnterpriseDashboardAsync(ct);
                var zones = await _apiClient.GetZonesAsync(ct: ct) ?? Array.Empty<ZoneSummaryDto>();
                ViewBag.Zones = zones;

                var totalCount = zones.Count;
                var safeSize = Math.Clamp(pageSize, 5, 50);
                var totalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / safeSize));
                var safePage = Math.Clamp(page, 1, totalPages);
                ViewBag.Page = safePage;
                ViewBag.PageSize = safeSize;
                ViewBag.TotalCount = totalCount;
                ViewBag.TotalPages = totalPages;
                ViewBag.PagedZones = zones.Skip((safePage - 1) * safeSize).Take(safeSize).ToList();

                ViewBag.ConsumptionReport = await _apiClient.GetConsumptionReportAsync(zoneId, null, range, startDate, endDate, ct);
                return View(dashboard);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EnterpriseAdmin Reports.");
                ViewBag.ApiError = "Unable to load enterprise reports from the Backend API.";
                ViewBag.Zones = Array.Empty<ZoneSummaryDto>();
                return View((EnterpriseDashboardDto?)null);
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
                ViewBag.Zones = await _apiClient.GetZonesAsync(ct: ct) ?? Array.Empty<ZoneSummaryDto>();
                var alerts = await _apiClient.GetAlertsAsync(null, zoneId, severity, status, page, pageSize, search, sortBy, sortDir, ct)
                    ?? new PagedResultDto<AlertDto>(Array.Empty<AlertDto>(), 0, page, pageSize);
                return View(alerts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EnterpriseAdmin Alerts.");
                ViewBag.ApiError = "Unable to load alerts from the Backend API.";
                ViewBag.Zones = Array.Empty<ZoneSummaryDto>();
                return View(new PagedResultDto<AlertDto>(Array.Empty<AlertDto>(), 0, page, pageSize));
            }
        }

        public async Task<IActionResult> AuditLogs(
            string? user = null,
            string? status = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? sortBy = null,
            string? sortDir = null,
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default)
        {
            ViewBag.UserFilter = user;
            ViewBag.Status = status;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;

            try
            {
                var logs = await _apiClient.GetAuditLogsAsync(user, status, fromDate, toDate, page, pageSize, sortBy, sortDir, ct)
                    ?? new PagedResultDto<AuditLogDto>(Array.Empty<AuditLogDto>(), 0, page, pageSize);
                return View(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EnterpriseAdmin AuditLogs.");
                ViewBag.ApiError = "Unable to load audit logs from the Backend API.";
                return View(new PagedResultDto<AuditLogDto>(Array.Empty<AuditLogDto>(), 0, page, pageSize));
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportAuditLogs(
            string format = "pdf",
            string? user = null,
            string? status = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken ct = default)
        {
            var file = await _apiClient.ExportAuditLogsReportAsync(format, user, status, fromDate, toDate, ct);
            if (file is null)
            {
                TempData["ErrorMessage"] = "Unable to export audit logs.";
                return RedirectToAction(nameof(AuditLogs), new { user, status, fromDate, toDate });
            }
            return File(file.Content, file.ContentType, file.FileName);
        }

        [HttpGet]
        public async Task<IActionResult> Settings(CancellationToken ct = default)
        {
            try
            {
                var settings = await _apiClient.GetEnterpriseSettingsAsync(ct);
                return View(settings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EnterpriseAdmin Settings.");
                ViewBag.ApiError = "Unable to load enterprise settings from the Backend API.";
                return View((EnterpriseSettingDto?)null);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Settings(UpdateEnterpriseSettingModel model, CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
            {
                return View(ToEnterpriseDto(model));
            }

            var result = await _apiClient.UpdateEnterpriseSettingsAsync(model, ct);
            if (!result.Success)
            {
                ApplyWriteErrors(result);
                return View(ToEnterpriseDto(model));
            }

            TempData["SuccessMessage"] = "Enterprise settings saved successfully.";
            return RedirectToAction(nameof(Settings));
        }

        private static EnterpriseSettingDto ToEnterpriseDto(UpdateEnterpriseSettingModel m) => new(
            m.DataRetentionDays,
            m.AutoLogoutMinutes,
            m.AuditLogRetentionDays,
            m.TimeZone,
            m.DefaultLanguage,
            m.Currency,
            m.DefaultEmailNotifications,
            m.DefaultSmsNotifications);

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

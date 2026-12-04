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
        private readonly ILogger<EnterpriseAdminController> _logger;

        public EnterpriseAdminController(IMdmsApiClient apiClient, ILogger<EnterpriseAdminController> logger)
        {
            _apiClient = apiClient;
            _logger = logger;
        }

        public IActionResult Index() => RedirectToAction(nameof(Dashboard));

        public async Task<IActionResult> Dashboard(CancellationToken ct = default)
        {
            try
            {
                var data = await _apiClient.GetEnterpriseDashboardAsync(ct);
                return View(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load EnterpriseAdmin Dashboard.");
                ViewBag.ApiError = "Unable to connect to the Backend API. Ensure MDMS.API is running.";
                return View((EnterpriseDashboardDto?)null);
            }
        }

        public async Task<IActionResult> Zones(CancellationToken ct = default)
        {
            try
            {
                var zones = await _apiClient.GetZonesAsync(ct) ?? Array.Empty<ZoneSummaryDto>();
                var users = await _apiClient.GetUsersAsync(null, ct);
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
                    var zones = await _apiClient.GetZonesAsync(ct);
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
            int page = 1,
            int pageSize = 15,
            CancellationToken ct = default)
        {
            ViewBag.ZoneId = zoneId;
            ViewBag.Search = search;
            ViewBag.Status = status;

            try
            {
                ViewBag.Zones = await _apiClient.GetZonesAsync(ct) ?? Array.Empty<ZoneSummaryDto>();
                var data = await _apiClient.GetMetersAsync(null, zoneId, search, status, page, pageSize, ct);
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

        public async Task<IActionResult> Users(int? year = null, CancellationToken ct = default)
        {
            try
            {
                var users = await _apiClient.GetUsersAsync(year, ct);
                ViewBag.Zones = await _apiClient.GetZonesAsync(ct) ?? Array.Empty<ZoneSummaryDto>();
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

        public async Task<IActionResult> Reports(CancellationToken ct = default)
        {
            try
            {
                var dashboard = await _apiClient.GetEnterpriseDashboardAsync(ct);
                var zones = await _apiClient.GetZonesAsync(ct) ?? Array.Empty<ZoneSummaryDto>();
                ViewBag.Zones = zones;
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
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default)
        {
            ViewBag.ZoneId = zoneId;
            ViewBag.Severity = severity;
            ViewBag.Status = status;

            try
            {
                ViewBag.Zones = await _apiClient.GetZonesAsync(ct) ?? Array.Empty<ZoneSummaryDto>();
                var alerts = await _apiClient.GetAlertsAsync(null, zoneId, severity, status, page, pageSize, ct)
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
            int page = 1,
            int pageSize = 20,
            CancellationToken ct = default)
        {
            ViewBag.UserFilter = user;
            ViewBag.Status = status;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            try
            {
                var logs = await _apiClient.GetAuditLogsAsync(user, status, fromDate, toDate, page, pageSize, ct)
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

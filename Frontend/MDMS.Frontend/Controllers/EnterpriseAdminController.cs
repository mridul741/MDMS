using System.Net.Http.Json;
using MDMS.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers;

public class EnterpriseAdminController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;

    public EnterpriseAdminController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    private HttpClient ApiClient =>
        _httpClientFactory.CreateClient("MDMSApi");

    public IActionResult Index()
    {
        return RedirectToAction(nameof(Dashboard));
    }

    public async Task<IActionResult> Dashboard()
    {
        var dashboard = await ApiClient.GetFromJsonAsync<EnterpriseDashboardViewModel>(
            "api/dashboard/enterprise");

        var zones = await ApiClient.GetFromJsonAsync<List<EnterpriseZoneSummaryViewModel>>(
            "api/zones");

        if (dashboard == null)
            return NotFound("Enterprise dashboard data could not be found.");

        ViewBag.Zones = zones ?? new List<EnterpriseZoneSummaryViewModel>();

        return View(dashboard);
    }

    public async Task<IActionResult> Zones()
    {
        var model = await ApiClient.GetFromJsonAsync<List<EnterpriseZoneSummaryViewModel>>(
            "api/zones");

        return View(model ?? new List<EnterpriseZoneSummaryViewModel>());
    }

    public async Task<IActionResult> ZoneDetails(int id)
    {
        if (id <= 0)
            return BadRequest("A valid zone ID is required.");

        var model = await ApiClient.GetFromJsonAsync<EnterpriseZoneDetailViewModel>(
            $"api/zones/{id}");

        if (model == null)
            return NotFound("Zone details could not be found.");

        return View(model);
    }

    public async Task<IActionResult> Meters(int page = 1)
    {
        page = Math.Max(page, 1);

        var model = await ApiClient.GetFromJsonAsync<EnterpriseMetersResponseViewModel>(
            $"api/meters?scope=enterprise&page={page}&pageSize=20");

        ViewBag.Page = page;

        return View(model ?? new EnterpriseMetersResponseViewModel());
    }

    public async Task<IActionResult> Users(int? year)
    {
        var url = "api/users";

        if (year.HasValue)
            url += $"?year={year.Value}";

        var model = await ApiClient.GetFromJsonAsync<EnterpriseUsersResponseViewModel>(url);

        return View(model ?? new EnterpriseUsersResponseViewModel());
    }

    public async Task<IActionResult> Reports()
    {
        var dashboard = await ApiClient.GetFromJsonAsync<EnterpriseDashboardViewModel>(
            "api/dashboard/enterprise");

        var zones = await ApiClient.GetFromJsonAsync<List<EnterpriseZoneSummaryViewModel>>(
            "api/zones");

        var model = new EnterpriseReportsViewModel
        {
            Dashboard = dashboard ?? new EnterpriseDashboardViewModel(),
            Zones = zones ?? new List<EnterpriseZoneSummaryViewModel>()
        };

        return View(model);
    }

    public async Task<IActionResult> Alerts(int page = 1)
    {
        page = Math.Max(page, 1);

        var model = await ApiClient.GetFromJsonAsync<EnterpriseAlertsResponseViewModel>(
            $"api/alerts?scope=enterprise&page={page}&pageSize=20");

        ViewBag.Page = page;

        return View(model ?? new EnterpriseAlertsResponseViewModel());
    }

    public async Task<IActionResult> AuditLogs(
        string? user,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        int page = 1)
    {
        page = Math.Max(page, 1);

        var query = new List<string>
        {
            $"page={page}",
            "pageSize=20"
        };

        if (!string.IsNullOrWhiteSpace(user))
            query.Add($"user={Uri.EscapeDataString(user)}");

        if (!string.IsNullOrWhiteSpace(status))
            query.Add($"status={Uri.EscapeDataString(status)}");

        if (fromDate.HasValue)
            query.Add($"fromDate={Uri.EscapeDataString(fromDate.Value.ToString("yyyy-MM-dd"))}");

        if (toDate.HasValue)
            query.Add($"toDate={Uri.EscapeDataString(toDate.Value.ToString("yyyy-MM-dd"))}");

        var url = "api/audit-logs?" + string.Join("&", query);

        var model = await ApiClient.GetFromJsonAsync<EnterpriseAuditLogsResponseViewModel>(url);

        ViewBag.User = user;
        ViewBag.Status = status;
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Page = page;

        return View(model ?? new EnterpriseAuditLogsResponseViewModel());
    }

    public async Task<IActionResult> Settings()
    {
        var model = await ApiClient.GetFromJsonAsync<EnterpriseSettingsViewModel>(
            "api/settings/enterprise");

        if (model == null)
            return NotFound("Enterprise settings could not be found.");

        return View(model);
    }
}

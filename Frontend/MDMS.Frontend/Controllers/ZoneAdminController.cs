using System.Net.Http.Json;
using MDMS.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers
{
    public class ZoneAdminController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public ZoneAdminController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        private HttpClient ApiClient =>
            _httpClientFactory.CreateClient("MDMSApi");

        public IActionResult Index() => RedirectToAction(nameof(Dashboard));

        public async Task<IActionResult> Dashboard()
        {
            var model = await ApiClient.GetFromJsonAsync<ZoneDashboardViewModel>(
                "api/dashboard/zone");

            if (model == null)
                return NotFound("Zone dashboard data could not be found.");

            return View(model);
        }

        public async Task<IActionResult> Meters(string? search, string? status, int page = 1)
        {
            var url = $"api/meters?scope=zone&page={page}&pageSize=10";

            if (!string.IsNullOrWhiteSpace(search))
                url += $"&search={Uri.EscapeDataString(search)}";

            if (!string.IsNullOrWhiteSpace(status))
                url += $"&status={Uri.EscapeDataString(status)}";

            var model = await ApiClient.GetFromJsonAsync<MetersListResponseViewModel>(url);

            ViewBag.Search = search;
            ViewBag.Status = status;

            return View(model ?? new MetersListResponseViewModel());
        }

        public async Task<IActionResult> MeterDetails(int id)
        {
            var model = await ApiClient.GetFromJsonAsync<MeterDetailViewModel>(
                $"api/meters/{id}");

            if (model == null)
                return NotFound("Meter was not found.");

            return View(model);
        }

        public async Task<IActionResult> Users(string? search, int page = 1)
        {
            var url = $"api/customers?page={page}&pageSize=10";

            if (!string.IsNullOrWhiteSpace(search))
                url += $"&search={Uri.EscapeDataString(search)}";

            var model = await ApiClient.GetFromJsonAsync<PagedResultViewModel<CustomerListItemViewModel>>(url);

            ViewBag.Search = search;

            return View(model ?? new PagedResultViewModel<CustomerListItemViewModel>());
        }

        public async Task<IActionResult> CustomerDetails(int id)
        {
            var model = await ApiClient.GetFromJsonAsync<CustomerDetailViewModel>(
                $"api/customers/{id}");

            if (model == null)
                return NotFound("Customer was not found.");

            return View(model);
        }

        public async Task<IActionResult> Reports()
        {
            var dashboard = await ApiClient.GetFromJsonAsync<ZoneDashboardViewModel>(
                "api/dashboard/zone");

            var meters = await ApiClient.GetFromJsonAsync<MetersListResponseViewModel>(
                "api/meters?scope=zone&page=1&pageSize=1");

            var customers = await ApiClient.GetFromJsonAsync<PagedResultViewModel<CustomerListItemViewModel>>(
                "api/customers?page=1&pageSize=1");

            var model = new ZoneReportsViewModel
            {
                Dashboard = dashboard ?? new ZoneDashboardViewModel(),
                TotalMeters = meters?.Meters.TotalCount ?? 0,
                TotalCustomers = customers?.TotalCount ?? 0,
                ConsumptionByZone = meters?.ConsumptionByZone ?? new List<ChartPointViewModel>()
            };

            return View(model);
        }

        public async Task<IActionResult> Alerts(string? severity, string? status, int page = 1)
        {
            var url = $"api/alerts?scope=zone&page={page}&pageSize=20";

            if (!string.IsNullOrWhiteSpace(severity))
                url += $"&severity={Uri.EscapeDataString(severity)}";

            if (!string.IsNullOrWhiteSpace(status))
                url += $"&status={Uri.EscapeDataString(status)}";

            var model = await ApiClient.GetFromJsonAsync<PagedResultViewModel<AlertViewModel>>(url);

            ViewBag.Severity = severity;
            ViewBag.Status = status;

            return View(model ?? new PagedResultViewModel<AlertViewModel>());
        }

        public async Task<IActionResult> Settings()
        {
            var model = await ApiClient.GetFromJsonAsync<ZoneSettingViewModel>(
                "api/settings/zone");

            if (model == null)
                return NotFound("Zone settings could not be found.");

            return View(model);
        }
    }
}

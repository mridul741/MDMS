
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MDMS.Frontend.ViewModels;

namespace MDMS.Frontend.Controllers
{
    public class EndUserController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public EndUserController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<IActionResult> Dashboard()
        {
            var client = _httpClientFactory.CreateClient("MDMSApi");

            var model = await client.GetFromJsonAsync<EndUserDashboardViewModel>(
                "api/dashboard/end-user"
            );

            return View(model);
        }

        public async Task<IActionResult> Bills()
        {
            var client = _httpClientFactory.CreateClient("MDMSApi");

            var model = await client.GetFromJsonAsync<BillsViewModel>(
                "api/bills?page=1&pageSize=10"
            );

            return View(model);
        }

        public async Task<IActionResult> BillDetails(int id)
        {
            var client = _httpClientFactory.CreateClient("MDMSApi");

            var model = await client.GetFromJsonAsync<BillDetailViewModel>(
                $"api/bills/{id}"
            );

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        public async Task<IActionResult> MeterData(string range = "Week")
        {
            var client = _httpClientFactory.CreateClient("MDMSApi");

            var dashboard = await client.GetFromJsonAsync<EndUserDashboardViewModel>(
                "api/dashboard/end-user"
            );

            if (dashboard == null || dashboard.SourceMeterId <= 0)
            {
                return NotFound("Meter information could not be found.");
            }

            var model = await client.GetFromJsonAsync<MeterDataViewModel>(
                $"api/meters/{dashboard.SourceMeterId}/readings?range={Uri.EscapeDataString(range)}"
            );

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        public async Task<IActionResult> Notifications(bool unreadOnly = false)
        {
            var client = _httpClientFactory.CreateClient("MDMSApi");

            var model = await client.GetFromJsonAsync<List<NotificationsViewModel>>(
                $"api/notifications?unreadOnly={unreadOnly.ToString().ToLowerInvariant()}"
            );

            return View(model ?? new List<NotificationsViewModel>());
        }

        public async Task<IActionResult> Profile()
        {
            var client = _httpClientFactory.CreateClient("MDMSApi");

            var model = await client.GetFromJsonAsync<ProfileViewModel>(
                "api/settings/profile"
            );

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }
    }
}

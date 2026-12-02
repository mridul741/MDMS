
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers
{
    public class ZoneAdminController : Controller
    {
        public IActionResult Index()
        {
            return RedirectToAction(nameof(Dashboard));
        }

        public IActionResult Dashboard() => View();

        public IActionResult Meters() => View();

        public IActionResult MeterDetails() => View();

        public IActionResult Users() => View();

        public IActionResult CustomerDetails() => View();

        public IActionResult Reports() => View();

        public IActionResult Alerts() => View();

        public IActionResult Settings() => View();
    }
}

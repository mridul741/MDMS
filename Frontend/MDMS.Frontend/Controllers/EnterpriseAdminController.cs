
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers
{
    public class EnterpriseAdminController : Controller
    {
        public IActionResult Index()
        {
            return RedirectToAction(nameof(Dashboard));
        }

        public IActionResult Dashboard() => View();

        public IActionResult Zones() => View();

        public IActionResult ZoneDetails() => View();

        public IActionResult Meters() => View();

        public IActionResult Users() => View();

        public IActionResult Reports() => View();

        public IActionResult Alerts() => View();

        public IActionResult AuditLogs() => View();

        public IActionResult Settings() => View();
    }
}

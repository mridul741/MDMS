using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers
{
    public class EndUserController : Controller
    {
        public IActionResult Dashboard()
        {
            return View();
        }
        public IActionResult Bills()
{
    return View();
}
public IActionResult BillDetails()
{
    return View();
}
public IActionResult MeterData()
{
    return View();
}
public IActionResult Notifications()
{
    return View();
}
public IActionResult Profile()
{
    return View();
}
    }
    
}

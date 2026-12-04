using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers;

public sealed class UtilityController : Controller
{
    [HttpGet("/maintenance")]
    public IActionResult Maintenance() => View();

    [HttpGet("/access-denied")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [HttpGet("/error/404")]
    public new IActionResult NotFound()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View();
    }

    [HttpGet("/error/500")]
    public IActionResult ServerError()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View();
    }

    [HttpGet("/error/{statusCode:int}")]
    public IActionResult HttpStatusCodeHandler(int statusCode)
    {
        Response.StatusCode = statusCode;
        return statusCode switch
        {
            StatusCodes.Status404NotFound => View("NotFound"),
            StatusCodes.Status403Forbidden => View("AccessDenied"),
            _ => View("ServerError")
        };
    }
}

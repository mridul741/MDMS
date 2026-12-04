using MDMS.Frontend.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers;

public sealed class AuthController : Controller
{
    [HttpGet("/login")]
    public IActionResult Login() => View(new LoginViewModel());

    [HttpPost("/login")]
    [ValidateAntiForgeryToken]
    public IActionResult Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Phase 1 boundary: UI validation prototype only (no real session or DB auth).
        ViewBag.ValidationNotice = "Form validated locally. Real authentication is scheduled for Phase 2 — use the temporary role links below to preview each area.";
        return View(model);
    }

    [HttpGet("/forgot-password")]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost("/forgot-password")]
    [ValidateAntiForgeryToken]
    public IActionResult ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Phase 1 boundary: do not send any email; display confirmation screen.
        TempData["ResetEmail"] = model.Email;
        return RedirectToAction(nameof(CheckEmail));
    }

    [HttpGet("/check-email")]
    public IActionResult CheckEmail()
    {
        ViewBag.Email = TempData["ResetEmail"] as string ?? "user@mdms.local";
        return View();
    }

    [HttpGet("/reset-password/{token?}")]
    public IActionResult ResetPassword(string? token)
    {
        return View(new ResetPasswordViewModel
        {
            Token = string.IsNullOrWhiteSpace(token) ? "demo-token" : token
        });
    }

    [HttpPost("/reset-password/{token?}")]
    [ValidateAntiForgeryToken]
    public IActionResult ResetPassword(string? token, ResetPasswordViewModel model)
    {
        model.Token = string.IsNullOrWhiteSpace(token) ? "demo-token" : token;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Phase 1 boundary: do not validate token or update database.
        return RedirectToAction(nameof(PasswordUpdated));
    }

    [HttpGet("/password-updated")]
    public IActionResult PasswordUpdated() => View();
}

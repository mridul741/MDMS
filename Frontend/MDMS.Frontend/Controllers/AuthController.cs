using System.Security.Claims;
using MDMS.Frontend.Services.Auth;
using MDMS.Frontend.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers;

public sealed class AuthController : Controller
{
    private readonly IAuthApiClient _authApiClient;

    public AuthController(IAuthApiClient authApiClient)
    {
        _authApiClient = authApiClient;
    }

    [HttpGet("/login")]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToRoleDashboard(User.FindFirstValue(ClaimTypes.Role));
        }
        return View(new LoginViewModel());
    }

    [HttpPost("/login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var outcome = await _authApiClient.LoginAsync(model.Email, model.Password, ct);
            if (!outcome.Success || outcome.Data is null)
            {
                ModelState.AddModelError(string.Empty, outcome.ErrorMessage ?? "Login failed.");
                return View(model);
            }

            var data = outcome.Data;
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, data.UserId.ToString()),
                new(ClaimTypes.Name, data.Name),
                new(ClaimTypes.Email, data.Email),
                new(ClaimTypes.Role, data.Role),
                new("AccessToken", data.AccessToken)
            };

            if (data.ZoneId.HasValue)
            {
                claims.Add(new Claim("ZoneId", data.ZoneId.Value.ToString()));
            }
            if (!string.IsNullOrWhiteSpace(data.ZoneName))
            {
                claims.Add(new Claim("ZoneName", data.ZoneName));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var props = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = data.ExpiresAtUtc
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);
            return RedirectToRoleDashboard(data.Role);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Unable to reach MDMS.API. Ensure the Backend API is running.");
            return View(model);
        }
    }

    [HttpGet("/logout")]
    [HttpPost("/logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await _authApiClient.LogoutAsync(ct);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/login");
    }

    [HttpGet("/forgot-password")]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost("/forgot-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _authApiClient.ForgotPasswordAsync(model.Email, ct);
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
    public async Task<IActionResult> ResetPassword(string? token, ResetPasswordViewModel model, CancellationToken ct)
    {
        model.Token = string.IsNullOrWhiteSpace(token) ? "demo-token" : token;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var outcome = await _authApiClient.ResetPasswordAsync(model.Email, model.Token, model.NewPassword, ct);
        if (!outcome.Success)
        {
            ModelState.AddModelError(string.Empty, outcome.ErrorMessage ?? "Password reset failed.");
            return View(model);
        }

        return RedirectToAction(nameof(PasswordUpdated));
    }

    [HttpGet("/password-updated")]
    public IActionResult PasswordUpdated() => View();

    private IActionResult RedirectToRoleDashboard(string? role) => role switch
    {
        "EnterpriseAdmin" => RedirectToAction("Dashboard", "EnterpriseAdmin"),
        "ZoneAdmin" => RedirectToAction("Dashboard", "ZoneAdmin"),
        _ => RedirectToAction("Dashboard", "EndUser")
    };
}

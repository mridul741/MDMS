using MDMS.Frontend.Models;
using MDMS.Frontend.Services.ApiClient;
using MDMS.Frontend.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers;

[Authorize]
public sealed class ProfileController : Controller
{
    private readonly IMdmsApiClient _apiClient;
    private readonly IAuthApiClient _authApiClient;
    private readonly ILogger<ProfileController> _logger;

    public ProfileController(
        IMdmsApiClient apiClient,
        IAuthApiClient authApiClient,
        ILogger<ProfileController> logger)
    {
        _apiClient = apiClient;
        _authApiClient = authApiClient;
        _logger = logger;
    }

    [HttpGet("/profile")]
    public async Task<IActionResult> Index(string tab = "profile", CancellationToken ct = default)
    {
        ViewBag.ActiveTab = tab;
        var profile = await SafeLoadProfileAsync(ct);
        ViewBag.ProfileModel = profile is not null
            ? new UpdateProfileModel
            {
                Name = profile.Name,
                Phone = profile.Phone,
                EmailNotificationsEnabled = profile.EmailNotificationsEnabled,
                SmsNotificationsEnabled = profile.SmsNotificationsEnabled
            }
            : new UpdateProfileModel();
        ViewBag.PasswordModel = new ChangePasswordModel();
        return View(profile);
    }

    [HttpPost("/profile/update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(UpdateProfileModel model, CancellationToken ct = default)
    {
        var current = await SafeLoadProfileAsync(ct);
        if (current is not null)
        {
            model.EmailNotificationsEnabled = current.EmailNotificationsEnabled;
            model.SmsNotificationsEnabled = current.SmsNotificationsEnabled;
        }

        if (!ModelState.IsValid)
        {
            ViewBag.ActiveTab = "profile";
            ViewBag.ProfileModel = model;
            ViewBag.PasswordModel = new ChangePasswordModel();
            return View("Index", current);
        }

        var result = await _apiClient.UpdateProfileAsync(model, ct);
        if (!result.Success)
        {
            ApplyWriteErrors(result);
            ViewBag.ActiveTab = "profile";
            ViewBag.ProfileModel = model;
            ViewBag.PasswordModel = new ChangePasswordModel();
            return View("Index", current);
        }

        TempData["SuccessMessage"] = "Profile details updated successfully.";
        return RedirectToAction(nameof(Index), new { tab = "profile" });
    }

    [HttpPost("/profile/notifications")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateNotifications(bool emailNotificationsEnabled, bool smsNotificationsEnabled, CancellationToken ct = default)
    {
        var current = await SafeLoadProfileAsync(ct);
        if (current is null)
        {
            TempData["ErrorMessage"] = "Unable to load your profile before saving notification preferences.";
            return RedirectToAction(nameof(Index), new { tab = "notifications" });
        }

        var model = new UpdateProfileModel
        {
            Name = current.Name,
            Phone = current.Phone,
            EmailNotificationsEnabled = emailNotificationsEnabled,
            SmsNotificationsEnabled = smsNotificationsEnabled
        };

        var result = await _apiClient.UpdateProfileAsync(model, ct);
        if (!result.Success)
        {
            TempData["ErrorMessage"] = result.ErrorMessage ?? "Unable to save notification preferences.";
            return RedirectToAction(nameof(Index), new { tab = "notifications" });
        }

        TempData["SuccessMessage"] = "Notification preferences saved.";
        return RedirectToAction(nameof(Index), new { tab = "notifications" });
    }

    [HttpPost("/profile/change-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordModel model, CancellationToken ct = default)
    {
        var current = await SafeLoadProfileAsync(ct);
        ViewBag.ProfileModel = current is not null
            ? new UpdateProfileModel
            {
                Name = current.Name,
                Phone = current.Phone,
                EmailNotificationsEnabled = current.EmailNotificationsEnabled,
                SmsNotificationsEnabled = current.SmsNotificationsEnabled
            }
            : new UpdateProfileModel();

        if (!ModelState.IsValid)
        {
            ViewBag.ActiveTab = "security";
            ViewBag.PasswordModel = model;
            return View("Index", current);
        }

        try
        {
            var outcome = await _authApiClient.ChangePasswordAsync(model.CurrentPassword, model.NewPassword, ct);
            if (!outcome.Success)
            {
                ModelState.AddModelError(string.Empty, outcome.ErrorMessage ?? "Unable to change password.");
                ViewBag.ActiveTab = "security";
                ViewBag.PasswordModel = model;
                return View("Index", current);
            }

            TempData["SuccessMessage"] = "Password changed successfully.";
            return RedirectToAction(nameof(Index), new { tab = "security" });
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Unable to connect to MDMS.API.");
            ViewBag.ActiveTab = "security";
            ViewBag.PasswordModel = model;
            return View("Index", current);
        }
    }

    private async Task<UserProfileDto?> SafeLoadProfileAsync(CancellationToken ct)
    {
        try
        {
            var profile = await _apiClient.GetProfileAsync(null, ct);
            if (profile is null)
            {
                ViewBag.ApiError = "User profile was not found.";
            }
            return profile;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load user profile.");
            ViewBag.ApiError = "Unable to load profile from the Backend API.";
            return null;
        }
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

using MDMS.Frontend.Models;
using MDMS.Frontend.Services.ApiClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Frontend.Controllers;

[Authorize]
public sealed class NotificationsController : Controller
{
    private readonly IMdmsApiClient _apiClient;

    public NotificationsController(IMdmsApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet("/notifications/feed")]
    public async Task<IActionResult> Feed(bool unreadOnly = false, CancellationToken ct = default)
    {
        try
        {
            var feed = await _apiClient.GetNotificationFeedAsync(unreadOnly, ct)
                ?? new NotificationsFeedDto(0, Array.Empty<NotificationDto>());
            return Json(feed);
        }
        catch
        {
            return Json(new NotificationsFeedDto(0, Array.Empty<NotificationDto>()));
        }
    }

    [HttpPost("/notifications/{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken ct = default)
    {
        var result = await _apiClient.MarkNotificationReadAsync(id, ct);
        return result.Success ? Ok(new { success = true }) : BadRequest(new { success = false, message = result.ErrorMessage });
    }

    [HttpPost("/notifications/read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct = default)
    {
        var result = await _apiClient.MarkAllNotificationsReadAsync(ct);
        return result.Success ? Ok(new { success = true }) : BadRequest(new { success = false, message = result.ErrorMessage });
    }
}

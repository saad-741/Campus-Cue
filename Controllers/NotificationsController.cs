using System.Security.Claims;
using CampusCue.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusCue.Controllers;

[Authorize]
[Route("Notifications")]
public sealed class NotificationsController(IRealtimeNotificationService notifications) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("Recent")]
    public IActionResult Recent()
        => Json(notifications.GetRecentNotifications(UserId));

    [HttpPost("MarkRead")]
    [ValidateAntiForgeryToken]
    public IActionResult MarkRead([FromBody] MarkNotificationReadRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Id))
        {
            return BadRequest();
        }

        notifications.MarkRead(UserId, request.Id);
        return NoContent();
    }

    [HttpPost("MarkAllRead")]
    [ValidateAntiForgeryToken]
    public IActionResult MarkAllRead()
    {
        notifications.MarkAllRead(UserId);
        return NoContent();
    }

    public sealed class MarkNotificationReadRequest
    {
        public string Id { get; init; } = string.Empty;
    }
}

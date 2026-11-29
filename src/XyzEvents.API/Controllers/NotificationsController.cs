using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XyzEvents.Application.DTOs.Notifications;
using XyzEvents.Application.Services;

namespace XyzEvents.API.Controllers;

[Authorize]
public class NotificationsController : BaseApiController
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet("my")]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetMyNotifications(CancellationToken cancellationToken)
    {
        var result = await _notificationService.GetMyNotificationsAsync(CurrentUserId, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        await _notificationService.MarkAsReadAsync(id, CurrentUserId, cancellationToken);
        return NoContent();
    }
}


using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewProject.Api.Services;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Roles = "Customer")]
public class NotificationController : ControllerBase
{
    private readonly NotificationService _service;

    public NotificationController(NotificationService service)
    {
        _service = service;
    }

    private int CurrentUserId =>
        int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var notifications = await _service.GetNotifications(
            CurrentUserId,
            unreadOnly,
            page,
            pageSize,
            ct);

        var unreadCount = await _service.GetUnreadCount(
            CurrentUserId, ct);

        return Ok(new
        {
            UnreadCount = unreadCount,
            Notifications = notifications
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken ct = default)
    {
        if (id <= 0)
            return BadRequest();

        var notification = await _service.GetNotificationById(
            id, CurrentUserId, ct);

        return notification == null
            ? NotFound()
            : Ok(notification);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(
        CancellationToken ct)
    {
        var count = await _service.GetUnreadCount(
            CurrentUserId, ct);

        return Ok(new { count });
    }

    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> MarkRead(
        int id,
        CancellationToken ct)
    {
        var result = await _service.MarkAsRead(
            id, CurrentUserId, ct);

        return result
            ? Ok(new { success = true })
            : NotFound();
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllRead(
        CancellationToken ct)
    {
        await _service.MarkAllAsRead(CurrentUserId, ct);

        return Ok(new { success = true });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken ct)
    {
        var result = await _service.DeleteNotification(
            id, CurrentUserId, ct);

        return result
            ? Ok(new { success = true })
            : NotFound();
    }

    [HttpDelete("read")]
    public async Task<IActionResult> DeleteRead(
        CancellationToken ct)
    {
        await _service.DeleteReadNotifications(
            CurrentUserId, ct);

        return Ok(new { success = true });
    }
}

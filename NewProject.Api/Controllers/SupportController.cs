
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models;
using NewProject.Api.Models.AdminManagement;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/support")]
public class SupportController : ControllerBase
{
    private readonly AppDbContext _db;

    public SupportController(AppDbContext db)
    {
        _db = db;
    }

    private int? CurrentUserId
    {
        get
        {
            var value = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(value, out var id)
                ? id
                : null;
        }
    }

    // SUBMIT SUPPORT MESSAGE
    [HttpPost("contact")]
    [AllowAnonymous]
    public async Task<IActionResult> SubmitMessage(
        SupportContactRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var userId = CurrentUserId;

        User? user = null;

        if (userId.HasValue)
        {
            user = await _db.Users.FirstOrDefaultAsync(
                x => x.Id == userId.Value &&
                     !x.IsDeleted,
                ct);
        }

        var message = new SupportMessage
        {
            UserId = user?.Id,

            Name = user?.FullName ?? request.Name.Trim(),

            Email = user?.Email ?? request.Email.Trim(),

            Subject = request.Subject.Trim(),

            Message = request.Message.Trim(),

            Type = "Support",

            Status = "New",

            CreatedAtUtc = DateTime.UtcNow
        };

        _db.SupportMessages.Add(message);

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Your support message was submitted.",
            id = message.Id
        });
    }

    // GET CUSTOMER MESSAGES
    [HttpGet("my-messages")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetMyMessages(
        CancellationToken ct)
    {
        if (!CurrentUserId.HasValue)
            return Unauthorized();

        var userId = CurrentUserId.Value;

        var messages = await _db.SupportMessages
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.Subject,
                x.Message,
                x.Type,
                x.Status,
                x.AdminReply,
                x.CreatedAtUtc,
                x.RepliedAtUtc
            })
            .ToListAsync(ct);

        return Ok(messages);
    }

    // GET UNREAD SUPPORT NOTIFICATIONS
    [HttpGet("unread-count")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetUnreadCount(
        CancellationToken ct)
    {
        if (!CurrentUserId.HasValue)
            return Unauthorized();

        var count = await _db.Notifications
            .CountAsync(x =>
                x.UserId == CurrentUserId.Value &&
                x.Type == "Support" &&
                !x.IsRead,
                ct);

        return Ok(new { count });
    }

    // MARK SUPPORT NOTIFICATIONS AS READ
    [HttpPut("mark-read")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> MarkAsRead(
        CancellationToken ct)
    {
        if (!CurrentUserId.HasValue)
            return Unauthorized();

        var notifications = await _db.Notifications
            .Where(x =>
                x.UserId == CurrentUserId.Value &&
                x.Type == "Support" &&
                !x.IsRead)
            .ToListAsync(ct);

        foreach (var notification in notifications)
        {
            notification.IsRead = true;
        }

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Support notifications marked as read."
        });
    }
}

public class SupportContactRequest
{
    [Required, StringLength(150)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(150)]
    public string Subject { get; set; } = "";

    [Required, StringLength(4000)]
    public string Message { get; set; } = "";
}

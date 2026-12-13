
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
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
                ? id : null;
        }
    }

    // =========================================
    // EXISTING CONTACT SYSTEM - KEEP COMPATIBLE
    // =========================================

    [HttpPost("contact")]
    [AllowAnonymous]
    public async Task<IActionResult> SubmitMessage(
        SupportContactRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var userId = CurrentUserId;

        var user = userId.HasValue
            ? await _db.Users.FirstOrDefaultAsync(
                x => x.Id == userId.Value && !x.IsDeleted, ct)
            : null;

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

    [HttpGet("my-messages")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetMyMessages(
        CancellationToken ct)
    {
        if (!CurrentUserId.HasValue)
            return Unauthorized();

        var messages = await _db.SupportMessages
            .AsNoTracking()
            .Where(x => x.UserId == CurrentUserId.Value)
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

    [HttpGet("unread-count")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetUnreadCount(
        CancellationToken ct)
    {
        if (!CurrentUserId.HasValue)
            return Unauthorized();

        var count = await _db.Notifications.CountAsync(x =>
            x.UserId == CurrentUserId.Value &&
            x.Type == "Support" && !x.IsRead, ct);

        return Ok(new { count });
    }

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
                x.Type == "Support" && !x.IsRead)
            .ToListAsync(ct);

        foreach (var item in notifications)
            item.IsRead = true;

        await _db.SaveChangesAsync(ct);

        return Ok(new { success = true });
    }

    // =========================================
    // MESSENGER SYSTEM
    // =========================================

    // GET CUSTOMER'S OWN CONVERSATION

    [HttpGet("chat")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetChat(
        CancellationToken ct)
    {
        if (!CurrentUserId.HasValue)
            return Unauthorized();

        var userId = CurrentUserId.Value;
        var customer = await _db.Users
    .AsNoTracking()
    .Where(x => x.Id == userId)
    .Select(x => new
    {
        x.FullName,
        x.ProfileImage
    })
    .FirstOrDefaultAsync(ct);

        var conversation = await _db.SupportConversations
            .Include(x => x.Messages)
            .FirstOrDefaultAsync(
                x => x.CustomerId == userId, ct);

        if (conversation == null)
        {
            return Ok(new
            {
                conversationId = (int?)null,
                status = "New",
                messages = Array.Empty<object>(),
                customerName = customer?.FullName ?? "Customer",
                customerAvatar = customer?.ProfileImage,
            });
        }

        // Customer has opened the chat.
        foreach (var message in conversation.Messages.Where(
            x => x.SenderRole == "Admin" &&
                 !x.IsReadByCustomer))
        {
            message.IsReadByCustomer = true;
        }

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            conversationId = conversation.Id,
            status = conversation.Status,

            messages = conversation.Messages
                .OrderBy(x => x.SentAtUtc)
                .Select(x => new
                {
                    x.Id,
                    x.Content,
                    x.SenderRole,
                    x.SentAtUtc,
                    x.IsReadByCustomer
                })
        });
    }

    // SEND CUSTOMER MESSAGE

    [HttpPost("chat/messages")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> SendChatMessage(
        SendChatMessageRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        if (!CurrentUserId.HasValue)
            return Unauthorized();

        var userId = CurrentUserId.Value;

        var user = await _db.Users.FirstOrDefaultAsync(
            x => x.Id == userId && !x.IsDeleted && x.IsActive,
            ct);

        if (user == null)
            return Unauthorized();

        var conversation =
            await _db.SupportConversations
                .FirstOrDefaultAsync(
                    x => x.CustomerId == userId, ct);

        if (conversation == null)
        {
            conversation = new SupportConversation
            {
                CustomerId = userId,
                Subject = "NOYA Support",
                Status = "New",
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };

            _db.SupportConversations.Add(conversation);

            await _db.SaveChangesAsync(ct);
        }

        var now = DateTime.UtcNow;

        conversation.Status = "New";
        conversation.UpdatedAtUtc = now;

        var message = new SupportChatMessage
        {
            ConversationId = conversation.Id,
            SenderUserId = userId,
            SenderRole = "Customer",
            Content = request.Content.Trim(),
            SentAtUtc = now,
            IsReadByAdmin = false,
            IsReadByCustomer = true
        };

        _db.SupportChatMessages.Add(message);

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            success = true,
            conversationId = conversation.Id,
            messageId = message.Id,
            sentAtUtc = message.SentAtUtc
        });
    }

    // CUSTOMER UNREAD ADMIN REPLIES

    [HttpGet("chat/unread-count")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetChatUnreadCount(
        CancellationToken ct)
    {
        if (!CurrentUserId.HasValue)
            return Unauthorized();

        var count = await _db.SupportChatMessages
            .CountAsync(x =>
                x.Conversation.CustomerId == CurrentUserId.Value &&
                x.SenderRole == "Admin" &&
                !x.IsReadByCustomer, ct);

        return Ok(new { count });
    }
}

public class SendChatMessageRequest
{
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Content { get; set; } = "";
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

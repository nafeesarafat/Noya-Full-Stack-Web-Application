
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models.AdminManagement;
using NewProject.Api.Services;
using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/support")]
[Authorize(Roles = "Admin")]
public class AdminSupportController : ControllerBase
{
    private readonly AppDbContext _db;

    private readonly NotificationService _notificationService;

    public AdminSupportController(
        AppDbContext db,
        NotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
    } 


    // =========================================
    // MESSENGER ADMIN INBOX
    // =========================================

    // CONVERSATION LIST

    [HttpGet("chat")]
    public async Task<IActionResult> GetConversations(
        [FromQuery] string? search,
        CancellationToken ct)
    {
        try
        {
            var query = _db.SupportConversations
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(x =>
                    (x.Customer != null &&
                     (x.Customer.FullName.Contains(search) ||
                      x.Customer.Email.Contains(search))) ||
                    (x.GuestName != null && x.GuestName.Contains(search)) ||
                    (x.GuestEmail != null && x.GuestEmail.Contains(search)));
            }

            var conversations = await query
                .OrderByDescending(x => x.UpdatedAtUtc)
                .Select(x => new
                {
                    x.Id,

                    CustomerName = x.Customer != null
                        ? x.Customer.FullName
                        : x.GuestName ?? "Guest customer",
                    CustomerEmail = x.Customer != null
                        ? x.Customer.Email
                        : x.GuestEmail ?? "",
                    CustomerAvatar = x.Customer != null
                        ? x.Customer.ProfileImage
                        : null,

                    x.Status,
                    x.UpdatedAtUtc,

                    UnreadCount = x.Messages.Count(m =>
                        m.SenderRole == "Customer" &&
                        !m.IsReadByAdmin),

                    LastMessage = x.Messages
                        .OrderByDescending(m => m.SentAtUtc)
                        .Select(m => m.Content)
                        .FirstOrDefault(),

                    LastSenderRole = x.Messages
                        .OrderByDescending(m => m.SentAtUtc)
                        .Select(m => m.SenderRole)
                        .FirstOrDefault()
                })
                .ToListAsync(ct);

            return Ok(new
            {
                Total = conversations.Count,
                Unread = conversations.Sum(x => x.UnreadCount),
                Conversations = conversations
            });
        }
        catch (Exception ex)
        {
            // Log actual server-side exception.
            HttpContext.RequestServices
                .GetRequiredService<ILogger<AdminSupportController>>()
                .LogError(ex, "Failed to load admin support conversations.");

            return StatusCode(500, new
            {
                message = "Unable to load support conversations."
            });
        }
    }


    // OPEN CONVERSATION AND MARK CUSTOMER MESSAGES READ

    [HttpGet("chat/{id:int}")]
    public async Task<IActionResult> GetConversation(
        int id,
        CancellationToken ct)
    {
        var conversation = await _db.SupportConversations
            .Include(x => x.Customer)
            .Include(x => x.Messages)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (conversation == null)
            return NotFound();

        foreach (var message in conversation.Messages.Where(
            x => x.SenderRole == "Customer" &&
                 !x.IsReadByAdmin))
        {
            message.IsReadByAdmin = true;
        }

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            conversation.Id,
            CustomerName = conversation.Customer != null
                ? conversation.Customer.FullName
                : conversation.GuestName ?? "Guest customer",
            CustomerEmail = conversation.Customer != null
                ? conversation.Customer.Email
                : conversation.GuestEmail ?? "",
            CustomerAvatar = conversation.Customer != null
                ? conversation.Customer.ProfileImage
                : null,
            conversation.Subject,
            conversation.Status,

            Messages = conversation.Messages
                .OrderBy(x => x.SentAtUtc)
                .Select(x => new
                {
                    x.Id,
                    x.Content,
                    x.SenderRole,
                    x.SentAtUtc,
                    x.IsReadByAdmin,
                    x.IsReadByCustomer
                })
        });
    }

    [HttpDelete("chat/{id:int}")]
    public async Task<IActionResult> DeleteConversation(
        int id,
        CancellationToken ct)
    {
        if (id <= 0)
            return BadRequest(new { message = "Invalid conversation." });

        var conversation = await _db.SupportConversations
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (conversation == null)
            return NotFound(new { message = "Conversation not found." });

        _db.SupportConversations.Remove(conversation);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // ADMIN SENDS REPLY
    // Status changes automatically to Replied.

    [HttpPost("chat/{id:int}/reply")]
    public async Task<IActionResult> SendReply(
        int id,
        AdminChatReplyRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var conversation = await _db.SupportConversations
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (conversation == null)
            return NotFound();

        var now = DateTime.UtcNow;

        var message = new SupportChatMessage
        {
            ConversationId = conversation.Id,
            SenderUserId = null,
            SenderRole = "Admin",
            Content = request.Content.Trim(),
            SentAtUtc = now,
            IsReadByAdmin = true,
            IsReadByCustomer = false
        };

        conversation.Status = "Replied";
        conversation.UpdatedAtUtc = now;

        _db.SupportChatMessages.Add(message);

        if (conversation.CustomerId.HasValue)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = conversation.CustomerId,
                Title = "New NOYA Support reply",
                Message = "Our support team has replied to your conversation.",
                Type = "Support",
                ActionUrl = "/my-support",
                ReferenceId = conversation.Id,
                ReferenceType = "SupportConversation",
                CreatedAtUtc = now
            });
        }

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            success = true,
            messageId = message.Id,
            status = conversation.Status,
            sentAtUtc = message.SentAtUtc
        });
    }
}

public class SupportReplyRequest
{
    [Required]
    [StringLength(4000)]
    public string Reply { get; set; } = "";
}

public class SupportStatusRequest
{
    [Required]
    public string Status { get; set; } = "";
}

public class AdminChatReplyRequest
{
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Content { get; set; } = "";
}

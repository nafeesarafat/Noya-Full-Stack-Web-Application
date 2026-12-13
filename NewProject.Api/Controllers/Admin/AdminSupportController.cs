
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models.AdminManagement;

namespace NewProject.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/support")]
[Authorize(Roles = "Admin")]
public class AdminSupportController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminSupportController(AppDbContext db)
    {
        _db = db;
    }

    // =========================================
    // OLD SUPPORT SYSTEM - PRESERVED
    // =========================================

    [HttpGet]
    public async Task<IActionResult> GetMessages(
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.SupportMessages
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(x =>
                x.Name.Contains(search) ||
                x.Email.Contains(search) ||
                x.Subject.Contains(search));
        }

        var total = await query.CountAsync(ct);

        var messages = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                x.UserId,
                x.Name,
                x.Email,
                x.Subject,
                x.Message,
                x.Type,
                x.Status,
                x.AdminReply,
                x.CreatedAtUtc,
                x.RepliedAtUtc
            })
            .ToListAsync(ct);

        return Ok(new
        {
            Total = total,
            Page = page,
            PageSize = pageSize,
            Messages = messages
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetMessage(
        int id, CancellationToken ct)
    {
        var message = await _db.SupportMessages
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        return message == null
            ? NotFound()
            : Ok(message);
    }

    [HttpPut("{id:int}/reply")]
    public async Task<IActionResult> Reply(
        int id,
        SupportReplyRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var message = await _db.SupportMessages
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (message == null)
            return NotFound();

        message.AdminReply = request.Reply.Trim();
        message.Status = "Replied";
        message.RepliedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        if (message.UserId.HasValue)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = message.UserId,
                Title = "Support reply received",
                Message = $"Our support team replied to: {message.Subject}",
                Type = "Support",
                CreatedAtUtc = DateTime.UtcNow
            });

            await _db.SaveChangesAsync(ct);
        }

        return Ok(new { message = "Reply saved successfully." });
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        SupportStatusRequest request,
        CancellationToken ct)
    {
        string[] validStatuses =
        {
            "New", "InProgress", "Replied", "Closed"
        };

        if (!validStatuses.Contains(request.Status))
            return BadRequest(new { message = "Invalid status." });

        var message = await _db.SupportMessages
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (message == null)
            return NotFound();

        message.Status = request.Status;

        await _db.SaveChangesAsync(ct);

        return Ok(new { message = "Status updated." });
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
                    x.Customer.FullName.Contains(search) ||
                    x.Customer.Email.Contains(search));
            }

            var conversations = await query
                .OrderByDescending(x => x.UpdatedAtUtc)
                .Select(x => new
                {
                    x.Id,

                    CustomerName = x.Customer.FullName,
                    CustomerEmail = x.Customer.Email,
                    CustomerAvatar = x.Customer.ProfileImage,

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
            CustomerName = conversation.Customer.FullName,
            CustomerEmail = conversation.Customer.Email,
            CustomerAvatar = conversation.Customer.ProfileImage,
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

        await _db.SaveChangesAsync(ct);

        _db.Notifications.Add(new Notification
        {
            UserId = conversation.CustomerId,
            Title = "New NOYA Support reply",
            Message = "Our support team has replied to your conversation.",
            Type = "Support",
            CreatedAtUtc = now
        });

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


using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models;
using NewProject.Api.Models.AdminManagement;
using NewProject.Api.Services;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/support")]
public class SupportController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly NotificationService _notificationService;

    public SupportController(
        AppDbContext db,
        NotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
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


    private async Task<SupportConversation> GetOrCreateCustomerConversationAsync(
        int customerId,
        string subject,
        DateTime now,
        CancellationToken ct)
    {
        var conversation = await _db.SupportConversations
            .FirstOrDefaultAsync(x => x.CustomerId == customerId, ct);

        if (conversation != null)
            return conversation;

        conversation = new SupportConversation
        {
            CustomerId = customerId,
            Subject = subject,
            Status = "New",
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _db.SupportConversations.Add(conversation);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            _db.Entry(conversation).State = EntityState.Detached;
            var existing = await _db.SupportConversations
                .FirstOrDefaultAsync(x => x.CustomerId == customerId, ct);

            if (existing == null)
                throw;

            return existing;
        }

        return conversation;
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
            .Where(x => x.Id == userId &&
                        x.Role == "Customer" &&
                        x.IsActive &&
                        !x.IsDeleted)
            .Select(x => new
            {
                x.FullName,
                x.Email,
                x.ProfileImage
            })
            .FirstOrDefaultAsync(ct);

        if (customer == null)
            return Unauthorized();

        var conversation = await _db.SupportConversations
            .Include(x => x.Messages)
            .FirstOrDefaultAsync(
                x => x.CustomerId == userId, ct);

        if (conversation == null)
        {
            return Ok(new
            {
                id = (int?)null,
                conversationId = (int?)null,
                subject = "NOYA Support",
                status = "New",
                messages = Array.Empty<object>(),
                customerName = customer.FullName,
                customerEmail = customer.Email,
                customerAvatar = customer.ProfileImage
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
            id = conversation.Id,
            conversationId = conversation.Id,
            subject = conversation.Subject,
            status = conversation.Status,
            customerName = customer.FullName,
            customerEmail = customer.Email,
            customerAvatar = customer.ProfileImage,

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
            x => x.Id == userId &&
                 x.Role == "Customer" &&
                 !x.IsDeleted &&
                 x.IsActive,
            ct);

        if (user == null)
            return Unauthorized();

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var now = DateTime.UtcNow;
        var conversation = await GetOrCreateCustomerConversationAsync(
            userId,
            "NOYA Support",
            now,
            ct);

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

        await _notificationService.AddAdminNotification(
    "New Customer Support Message",
    $"{user.FullName} has sent a new support message.",
    "Support",
    ct,
    actionUrl: $"/admin/support?conversationId={conversation.Id}",
    referenceId: conversation.Id,
    referenceType: "SupportConversation");

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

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

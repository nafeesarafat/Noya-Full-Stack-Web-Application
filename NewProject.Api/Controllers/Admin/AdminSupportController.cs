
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
        int id,
        CancellationToken ct)
    {
        var message = await _db.SupportMessages
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (message == null)
            return NotFound(new
            {
                message = "Support message not found."
            });

        return Ok(message);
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

        return Ok(new
        {
            message = "Reply saved successfully."
        });
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        SupportStatusRequest request,
        CancellationToken ct)
    {
        string[] validStatuses =
        {
            "New",
            "InProgress",
            "Replied",
            "Closed"
        };

        if (!validStatuses.Contains(request.Status))
            return BadRequest(new
            {
                message = "Invalid support status."
            });

        var message = await _db.SupportMessages
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (message == null)
            return NotFound();

        message.Status = request.Status;

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Support status updated."
        });
    }
}

public class SupportReplyRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(4000)]
    public string Reply { get; set; } = "";
}

public class SupportStatusRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    public string Status { get; set; } = "";
}


using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/support")]
[Authorize(Roles = "Customer")]
public class SupportController : ControllerBase
{
    private readonly AppDbContext _db;

    public SupportController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("my-messages")]
    public async Task<IActionResult> GetMyMessages(
        CancellationToken ct)
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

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
}

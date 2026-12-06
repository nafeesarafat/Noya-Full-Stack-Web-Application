
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/faqs")]
public class FaqController : ControllerBase
{
    private readonly AppDbContext _db;

    public FaqController(AppDbContext db)
    {
        _db = db;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetFaqs(
        CancellationToken ct)
    {
        var faqs = await _db.Faqs
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Category)
            .ThenBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Question,
                x.Answer,
                x.Category,
                x.DisplayOrder
            })
            .ToListAsync(ct);

        return Ok(faqs);
    }
}

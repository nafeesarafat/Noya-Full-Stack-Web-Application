
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models.AdminManagement;

namespace NewProject.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/faqs")]
[Authorize(Roles = "Admin")]
public class AdminFaqController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminFaqController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        CancellationToken ct)
    {
        var faqs = await _db.Faqs
            .AsNoTracking()
            .OrderBy(x => x.Category)
            .ThenBy(x => x.DisplayOrder)
            .ToListAsync(ct);

        return Ok(faqs);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        FaqRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var faq = new Faq
        {
            Question = request.Question.Trim(),
            Answer = request.Answer.Trim(),
            Category = request.Category.Trim(),
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Faqs.Add(faq);

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "FAQ created successfully.",
            faq
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        FaqRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var faq = await _db.Faqs
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (faq == null)
            return NotFound();

        faq.Question = request.Question.Trim();
        faq.Answer = request.Answer.Trim();
        faq.Category = request.Category.Trim();
        faq.DisplayOrder = request.DisplayOrder;
        faq.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "FAQ updated successfully."
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken ct)
    {
        var faq = await _db.Faqs
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (faq == null)
            return NotFound();

        _db.Faqs.Remove(faq);

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "FAQ deleted successfully."
        });
    }
}

public class FaqRequest
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(200)]
    public string Question { get; set; } = "";

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(3000)]
    public string Answer { get; set; } = "";

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(100)]
    public string Category { get; set; } = "General";

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;
}

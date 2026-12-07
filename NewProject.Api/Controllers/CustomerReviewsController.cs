
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models.AdminManagement;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/products/{productId:int}/reviews")]
public class CustomerReviewsController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomerReviewsController(AppDbContext db)
    {
        _db = db;
    }

    private int CustomerId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    // GET: Approved reviews for a product
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetReviews(
        int productId,
        CancellationToken ct)
    {
        var productExists = await _db.Products.AnyAsync(
            p => p.Id == productId && p.IsActive, ct);

        if (!productExists)
            return NotFound(new { message = "Product not found." });

        var reviews = await _db.CustomerReviews
            .AsNoTracking()
            .Where(r =>
                r.ProductId == productId &&
                r.Status == "Approved")
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new
            {
                r.Id,
                r.Rating,
                r.Comment,
                r.CreatedAtUtc,
                CustomerName = _db.Users
                    .Where(u => u.Id == r.UserId)
                    .Select(u => u.FullName)
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        return Ok(reviews);
    }

    // POST: Submit customer review
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<IActionResult> SubmitReview(
        int productId,
        SubmitCustomerReviewRequest request,
        CancellationToken ct)
    {
        if (request.Rating < 1 || request.Rating > 5)
            return BadRequest(new
            {
                message = "Rating must be between 1 and 5."
            });

        if (string.IsNullOrWhiteSpace(request.Comment))
            return BadRequest(new
            {
                message = "Please write your review."
            });

        if (request.Comment.Trim().Length > 1500)
            return BadRequest(new
            {
                message = "Review cannot exceed 1500 characters."
            });

        var productExists = await _db.Products.AnyAsync(
            p => p.Id == productId && p.IsActive, ct);

        if (!productExists)
            return NotFound(new { message = "Product not found." });

        // Customer must have purchased and received this product.
        var isEligible = await _db.Orders
            .AnyAsync(o =>
                o.UserId == CustomerId &&
                o.Status == "Delivered" &&
                o.Items.Any(i => i.ProductId == productId), ct);

        if (!isEligible)
            return BadRequest(new
            {
                message = "You can review this product only after it has been delivered."
            });

        // One review per customer per product.
        var alreadyReviewed = await _db.CustomerReviews
            .AnyAsync(r =>
                r.UserId == CustomerId &&
                r.ProductId == productId, ct);

        if (alreadyReviewed)
            return Conflict(new
            {
                message = "You have already reviewed this product."
            });

        var review = new CustomerReview
        {
            UserId = CustomerId,
            ProductId = productId,
            Rating = request.Rating,
            Comment = request.Comment.Trim(),
            Status = "Pending",
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.CustomerReviews.Add(review);

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Your review has been submitted and is awaiting admin approval.",
            review.Id,
            review.Status
        });
    }
}

public class SubmitCustomerReviewRequest
{
    public int Rating { get; set; }

    public string Comment { get; set; } = "";
}

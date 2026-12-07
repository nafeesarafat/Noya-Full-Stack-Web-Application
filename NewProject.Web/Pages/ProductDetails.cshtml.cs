
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class ProductDetailsModel : PageModel
{
    private readonly ProductApiClient _products;

    public ProductDetailsModel(ProductApiClient products)
    {
        _products = products;
    }

    public ProductDto? Product { get; private set; }

    public List<ProductReviewDto> Reviews { get; private set; } = [];

    public string? ErrorMessage { get; private set; }

    public string? ReviewMessage { get; private set; }

    public string GetImageUrl(string? path)
        => _products.ImageUrl(path);

    [BindProperty]
    public SubmitProductReviewDto ReviewInput { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(
        int id,
        CancellationToken ct)
    {
        await LoadPageAsync(id, ct);

        if (Product is null && ErrorMessage is null)
            return NotFound();

        return Page();
    }

    // CUSTOMER REVIEW SUBMISSION
    public async Task<IActionResult> OnPostReviewAsync(
        int id,
        CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AuthToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            return RedirectToPage("/LoginPage", new
            {
                ReturnUrl = $"/products/{id}"
            });
        }

        if (ReviewInput.Rating < 1 ||
            ReviewInput.Rating > 5)
        {
            ReviewMessage = "Please select a valid rating.";
            await LoadPageAsync(id, ct);
            return Page();
        }

        if (string.IsNullOrWhiteSpace(ReviewInput.Comment) ||
            ReviewInput.Comment.Trim().Length > 1500)
        {
            ReviewMessage =
                "Please enter a review between 1 and 1500 characters.";

            await LoadPageAsync(id, ct);
            return Page();
        }

        try
        {
            await _products.SubmitReviewAsync(
                id,
                ReviewInput,
                token,
                ct);

            ReviewMessage =
                "Thank you! Your review has been submitted and is awaiting approval.";

            ReviewInput = new SubmitProductReviewDto();
        }
        catch (HttpRequestException ex)
        {
            ReviewMessage = ex.Message;
        }

        await LoadPageAsync(id, ct);

        return Page();
    }

    private async Task LoadPageAsync(
        int id,
        CancellationToken ct)
    {
        try
        {
            Product = await _products.GetPublicByIdAsync(id, ct);

            if (Product is not null)
            {
                Reviews = await _products.GetReviewsAsync(id, ct);
            }
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode ==
                System.Net.HttpStatusCode.NotFound)
            {
                Product = null;
                return;
            }

            ErrorMessage =
                "Unable to load product details. Please try again.";
        }
    }
}

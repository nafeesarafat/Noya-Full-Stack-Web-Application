
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class SearchModel : PageModel
{
    private readonly ShoppingApiClient _shopping;

    public SearchModel(ShoppingApiClient shopping)
    {
        _shopping = shopping;
    }

    public List<ProductDto> Products { get; set; } = [];

    public string? ErrorMessage { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    public string GetImageUrl(string? path)
        => _shopping.ImageUrl(path);

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        // Keep admin users on their dashboard
        string? role =
            HttpContext.Session.GetString("UserRole");

        if (string.Equals(
            role,
            "Admin",
            StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToPage("/Dashboard");
        }

        if (string.IsNullOrWhiteSpace(Search))
        {
            return Page();
        }

        try
        {
            Products = await _shopping.GetProductsAsync(
                search: Search.Trim(),
                ct: ct);
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAddToCartAsync(
        int productId,
        CancellationToken ct)
    {
        string? token =
            HttpContext.Session.GetString("AuthToken");

        string? role =
            HttpContext.Session.GetString("UserRole");

        if (string.IsNullOrWhiteSpace(token) ||
            !string.Equals(
                role,
                "Customer",
                StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToPage("/LoginPage");
        }

        try
        {
            await _shopping.AddToCartAsync(
                new AddCartItemRequest
                {
                    ProductId = productId,
                    Quantity = 1
                },
                token,
                ct);

            TempData["SuccessMessage"] =
                "Product added to your cart.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage(
            "/Search",
            new { Search });
    }
}

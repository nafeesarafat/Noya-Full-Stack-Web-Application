
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class ProductsModel : PageModel
{
    private readonly ShoppingApiClient _api;

    public ProductsModel(ShoppingApiClient api)
    {
        _api = api;
    }

    public List<ProductDto> Products { get; set; } = [];

    public List<CategoryDto> Categories { get; set; } = [];

    public List<BrandDto> Brands { get; set; } = [];

    public string? ErrorMessage { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? BrandId { get; set; }

    public string GetImageUrl(string? path)
        => _api.ImageUrl(path);

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        // Redirect Admin to Dashboard
        string? role =
            HttpContext.Session.GetString("UserRole");

        if (string.Equals(
            role,
            "Admin",
            StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToPage("/Dashboard");
        }

        try
        {
            Products = await _api.GetProductsAsync(
                CategoryId,
                BrandId,
                Search,
                ct);

            Categories = await _api.GetCategoriesAsync(ct);

            Brands = await _api.GetBrandsAsync(ct);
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
            await _api.AddToCartAsync(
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
            new { Search, CategoryId, BrandId });
    }
}

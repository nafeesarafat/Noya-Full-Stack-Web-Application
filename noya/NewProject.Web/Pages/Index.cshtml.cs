
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class IndexModel : PageModel
{
    private readonly ProductApiClient _products;
    private readonly ShoppingApiClient _shopping;

    public IndexModel(
        ProductApiClient products,
        ShoppingApiClient shopping)
    {
        _products = products;
        _shopping = shopping;
    }

    public List<ProductDto> Products { get; set; } = [];

    public List<ProductDto> GamingProducts { get; set; } = [];
    public List<CategoryDto> Categories { get; set; } = [];


    public string? ErrorMessage { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? BrandId { get; set; }

    public string GetImageUrl(string? path)
        => _products.ImageUrl(path);


    public string GetCategoryImage(string? categoryName)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
            return "/images/categories/default.png";

        string name = categoryName.ToLowerInvariant();

        if (name.Contains("headphone") || name.Contains("audio"))
            return "/images/categories/audio.png";


        if (name.Contains("mobile") || name.Contains("phone"))
            return "/images/categories/mobile.png";

        if (name.Contains("laptop") || name.Contains("computer"))
            return "/images/categories/laptops.png";

        if (name.Contains("watch"))
            return "/images/categories/smartwatch.png";

        if (name.Contains("accessor"))
            return "/images/categories/accessories.png";

        if (name.Contains("home") || name.Contains("appliance"))
            return "/images/categories/home-appliances.png";

        if (name.Contains("fashion") || name.Contains("cloth"))
            return "/images/categories/fashion.png";

        if (name.Contains("camera"))
            return "/images/categories/camera.png";

        return "/images/categories/default.png";
    }



    public async Task<IActionResult> OnGetAsync(
    CancellationToken ct)
    {
        try
        {
            // Load normal homepage products
            Products = await _shopping.GetProductsAsync(
                CategoryId,
                BrandId,
                Search,
                ct);

            // Load all products separately for gaming section
            var allProducts = Products;

            // If homepage is filtered, fetch all products again
            if (CategoryId.HasValue ||
                BrandId.HasValue ||
                !string.IsNullOrWhiteSpace(Search))
            {
                allProducts = await _shopping.GetProductsAsync(
                    ct: ct);
            }

            // Select gaming products using category name
            GamingProducts = allProducts
                .Where(p =>
                    p.CategoryName != null &&
                    (
                        p.CategoryName.Contains(
                            "Gaming",
                            StringComparison.OrdinalIgnoreCase)
                        ||
                        p.CategoryName.Contains(
                            "Game",
                            StringComparison.OrdinalIgnoreCase)
                    ))
                .ToList();
        }
        catch (HttpRequestException)
        {
            ErrorMessage =
                "Unable to load products. Please try again later.";

            GamingProducts = [];
        }

        try
        {
            Categories = await _shopping.GetCategoriesAsync(ct);
        }
        catch (HttpRequestException)
        {
            Categories = [];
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

            return RedirectToPage("/Cart");
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToPage();
        }
    }

    public IActionResult OnPostLogout()
    {
        HttpContext.Session.Clear();

        return RedirectToPage("/Index");
    }
}


using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class AddProductModel : PageModel
{
    private readonly ProductApiClient _products;
    private readonly ShoppingApiClient _shopping;

    public AddProductModel(
        ProductApiClient products,
        ShoppingApiClient shopping)
    {
        _products = products;
        _shopping = shopping;
    }

    public List<CategoryDto> Categories { get; set; } = [];
    public List<BrandDto> Brands { get; set; } = [];

    public string? ErrorMessage { get; set; }
    public string? CatalogErrorMessage { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(160, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [BindProperty]
    [StringLength(200)]
    public string? Slug { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "SKU is required.")]
    [StringLength(50, MinimumLength = 2)]
    [RegularExpression(
        @"^[A-Za-z0-9][A-Za-z0-9\-_]*$",
        ErrorMessage = "Enter a valid SKU.")]
    public string SKU { get; set; } = "";

    [BindProperty]
    [StringLength(2000)]
    public string? Description { get; set; }

    [BindProperty]
    [StringLength(500)]
    public string? ImageUrl { get; set; }

    [BindProperty]
    [Range(0.01, 999999999)]
    public decimal Price { get; set; }

    [BindProperty]
    [Range(0, 999999999)]
    public decimal? CompareAtPrice { get; set; }

    [BindProperty]
    [Range(0, 999999999)]
    public decimal CostPrice { get; set; }

    [BindProperty]
    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [BindProperty]
    [Range(0, int.MaxValue)]
    public int MinimumStockLevel { get; set; } = 5;

    [BindProperty]
    [Range(0.001, 999999)]
    public decimal? Weight { get; set; }

    [BindProperty]
    [Range(0, 1200)]
    public int? WarrantyMonths { get; set; }

    [BindProperty]
    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a category.")]
    public int CategoryId { get; set; }

    [BindProperty]
    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a brand.")]
    public int BrandId { get; set; }

    [BindProperty]
    public bool IsNewArrival { get; set; }

    [BindProperty]
    public bool IsActive { get; set; } = true;


    private bool IsAdmin()
    {
        var token =
            HttpContext.Session.GetString("AuthToken");

        var role =
            HttpContext.Session.GetString("UserRole");

        return !string.IsNullOrWhiteSpace(token)
            && string.Equals(
                role,
                "Admin",
                StringComparison.OrdinalIgnoreCase);
    }


    private async Task LoadCatalogAsync(
        CancellationToken ct)
    {
        Categories = [];
        Brands = [];

        try
        {
            Categories =
                await _shopping.GetCategoriesAsync(ct);
        }
        catch (Exception ex)
        {
            CatalogErrorMessage =
                "Unable to load categories: " + ex.Message;
        }

        try
        {
            Brands =
                await _shopping.GetBrandsAsync(ct);
        }
        catch (Exception ex)
        {
            CatalogErrorMessage =
                string.IsNullOrWhiteSpace(CatalogErrorMessage)
                    ? "Unable to load brands: " + ex.Message
                    : CatalogErrorMessage + " | Unable to load brands: " + ex.Message;
        }
    }


    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        await LoadCatalogAsync(ct);

        return Page();
    }


    public async Task<IActionResult> OnPostAsync(
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        await LoadCatalogAsync(ct);

        // Check catalogue loading.
        if (Categories.Count == 0)
        {
            ModelState.AddModelError(
                nameof(CategoryId),
                "No categories are available. Check the Category API.");
        }

        if (Brands.Count == 0)
        {
            ModelState.AddModelError(
                nameof(BrandId),
                "No brands are available. Check the Brand API.");
        }

        // Validate selected catalogue IDs.
        if (!Categories.Any(c => c.Id == CategoryId))
        {
            ModelState.AddModelError(
                nameof(CategoryId),
                "Please select a valid category.");
        }

        if (!Brands.Any(b => b.Id == BrandId))
        {
            ModelState.AddModelError(
                nameof(BrandId),
                "Please select a valid brand.");
        }

        if (!string.IsNullOrWhiteSpace(ImageUrl) &&
            (!Uri.TryCreate(
                ImageUrl,
                UriKind.Absolute,
                out var imageUri) ||
             (imageUri.Scheme != Uri.UriSchemeHttp &&
              imageUri.Scheme != Uri.UriSchemeHttps)))
        {
            ModelState.AddModelError(
                nameof(ImageUrl),
                "Enter a valid HTTP or HTTPS image URL.");
        }

        if (CompareAtPrice.HasValue &&
            CompareAtPrice.Value > 0 &&
            CompareAtPrice.Value <= Price)
        {
            ModelState.AddModelError(
                nameof(CompareAtPrice),
                "Compare at price must be greater than selling price.");
        }

        if (CostPrice > Price)
        {
            ModelState.AddModelError(
                nameof(CostPrice),
                "Cost price cannot exceed selling price.");
        }

        if (!ModelState.IsValid)
        {
            ErrorMessage =
                "Please correct the errors in the form.";

            return Page();
        }

        var token =
            HttpContext.Session.GetString("AuthToken")!;

        try
        {
            var request = new ProductInsertRequestDto
            {
                Name = Name.Trim(),

                Description = Description?.Trim() ?? "",

                SKU = SKU.Trim(),

                Slug = string.IsNullOrWhiteSpace(Slug)
                    ? null
                    : Slug.Trim(),

                Price = Price,

                CompareAtPrice = CompareAtPrice,

                CostPrice = CostPrice,

                Weight = Weight,

                WarrantyMonths = WarrantyMonths,

                StockQuantity = StockQuantity,

                MinimumStockLevel = MinimumStockLevel,

                IsNewArrival = IsNewArrival,

                CategoryId = CategoryId,

                BrandId = BrandId,

                ImageUrl = ImageUrl?.Trim(),

                IsActive = IsActive
            };

            await _products.CreateAsync(
                request,
                token,
                ct);

            TempData["SuccessMessage"] =
                "Product created successfully!";

            return RedirectToPage("/Dashboard");
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (TaskCanceledException)
        {
            ErrorMessage =
                "The API request timed out. Please try again.";
        }
        catch (Exception)
        {
            ErrorMessage =
                "An unexpected error occurred while creating the product.";
        }

        return Page();
    }
}

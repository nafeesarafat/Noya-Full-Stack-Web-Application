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

    public string? ErrorMessage { get; private set; }

    public string GetImageUrl(string? path)
        => _products.ImageUrl(path);

    public async Task<IActionResult> OnGetAsync(
        int id,
        CancellationToken ct)
    {
        try
        {
            Product = await _products.GetPublicByIdAsync(
                id,
                ct);

            if (Product is null)
                return NotFound();

            return Page();
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode ==
                System.Net.HttpStatusCode.NotFound)
            {
                return NotFound();
            }

            ErrorMessage =
                "Unable to load product details. Please try again.";

            return Page();
        }
    }
}
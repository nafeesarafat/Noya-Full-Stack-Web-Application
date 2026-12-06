
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class CategoriesModel : PageModel
{
    private readonly ShoppingApiClient _api;

    public CategoriesModel(ShoppingApiClient api)
    {
        _api = api;
    }

    public List<CategoryDto> Categories { get; set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        Categories = await _api.GetCategoriesAsync(ct);
    }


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

}

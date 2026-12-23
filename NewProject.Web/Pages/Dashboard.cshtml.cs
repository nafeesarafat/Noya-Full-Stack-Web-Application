
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.Ui.Models.Admin;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class DashboardModel : PageModel
{
    private readonly ProductApiClient _products;
    private readonly AdminDashboardApiClient _dashboardApi;

    public DashboardModel(
        ProductApiClient products,
        AdminDashboardApiClient dashboardApi)
    {
        _products = products;
        _dashboardApi = dashboardApi;
    }

    public string FullName { get; private set; }
        = "Administrator";

    public DashboardData Dashboard { get; private set; }
        = new();

    public List<ProductDto> Products { get; private set; }
        = [];
    public OrderAnalyticsData OrderAnalytics { get; private set; }
        = new();

    public InventorySummaryDto InventorySummary { get; private set; }
        = new();

    public string? ErrorMessage { get; private set; }

    public string GetImageUrl(string? path)
        => _products.ImageUrl(path);

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        FullName =
            HttpContext.Session.GetString("UserName")
            ?? "Administrator";

        var token =
            HttpContext.Session.GetString("AuthToken")!;

        try
        {
            // Load dashboard analytics.
            Dashboard = await _dashboardApi
                .GetDashboardAsync(token, ct);

            // Load products using your existing API.
            Products = await _products.GetAllAsync(
                token, ct);

            Products = Products
                .OrderByDescending(p => p.Id)
                .ToList();

            InventorySummary = await _dashboardApi
                .GetInventorySummaryAsync(token, ct);

            OrderAnalytics = await _dashboardApi
                .GetOrderAnalyticsAsync(token, ct);
        }

        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
        }

        return Page();
    }

    public IActionResult OnPostLogout()
    {
        HttpContext.Session.Clear();

        return RedirectToPage("/LoginPage");
    }

    public async Task<IActionResult> OnPostDeleteAsync(
        int productId,
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            await _products.DeleteAsync(
                productId,
                HttpContext.Session.GetString("AuthToken")!,
                ct);

            TempData["SuccessMessage"] =
                "Product deleted successfully.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage();
    }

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
}

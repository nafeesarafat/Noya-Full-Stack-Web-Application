
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models.Admin;
using NewProject.UI.Services;

namespace NewProject.UI.Pages.Admin;

public class InventoryModel : PageModel
{
    private readonly AdminManagementApiClient _api;

    public InventoryModel(AdminManagementApiClient api)
    {
        _api = api;
    }

    public InventoryOverview Overview { get; set; } = new();

    public InventoryProductResponse Result { get; set; } = new();

    public StockHistoryResponse History { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? Filter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty]
    public int ProductId { get; set; }

    [BindProperty]
    public int ChangeQuantity { get; set; }

    [BindProperty]
    public string MovementType { get; set; } = "Adjustment";

    [BindProperty]
    public string Reason { get; set; } = "";

    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            var token = Token();

            Overview = await _api.GetAsync<InventoryOverview>(
                "api/admin/inventory/overview", token, ct);

            var url = "api/admin/inventory/products?page=1&pageSize=100";

            if (!string.IsNullOrWhiteSpace(Filter))
                url += $"&filter={Uri.EscapeDataString(Filter)}";

            if (!string.IsNullOrWhiteSpace(Search))
                url += $"&search={Uri.EscapeDataString(Search)}";

            Result = await _api.GetAsync<InventoryProductResponse>(
                url, token, ct);

            History = await _api.GetAsync<StockHistoryResponse>(
                "api/admin/inventory/history?page=1",
                token, ct);
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAdjustAsync(
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.PostAsync(
                "api/admin/inventory/adjust",
                new
                {
                    ProductId,
                    ChangeQuantity,
                    MovementType,
                    Reason
                },
                Token(), ct);

            TempData["SuccessMessage"] =
                "Stock updated successfully.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage(new { Filter, Search });
    }

    private string Token() =>
        HttpContext.Session.GetString("AuthToken") ?? "";

    private bool IsAdmin() =>
        !string.IsNullOrWhiteSpace(Token()) &&
        HttpContext.Session.GetString("UserRole") == "Admin";
}

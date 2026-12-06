
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models.Admin;
using NewProject.UI.Services;

namespace NewProject.UI.Pages.Admin;

public class OrdersModel : PageModel
{
    private readonly AdminManagementApiClient _api;

    public OrdersModel(AdminManagementApiClient api)
    {
        _api = api;
    }

    public OrderStatistics Statistics { get; set; } = new();

    public OrderListResponse Result { get; set; } = new();

    public List<ShippingMethodDto> ShippingMethods { get; set; } = [];

    public List<RefundDto> Refunds { get; set; } = [];

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty]
    public int OrderId { get; set; }

    [BindProperty]
    public string NewStatus { get; set; } = "";

    [BindProperty]
    public int ShippingMethodId { get; set; }

    [BindProperty]
    public string? ShipmentNotes { get; set; }

    [BindProperty]
    public int RefundId { get; set; }

    [BindProperty]
    public string RefundStatus { get; set; } = "";

    [BindProperty]
    public string? AdminNote { get; set; }

    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        await LoadData(ct);

        return Page();
    }

    public async Task<IActionResult> OnPostUpdateStatusAsync(
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.PutAsync(
                $"api/admin/orders/{OrderId}/status",
                new { Status = NewStatus },
                Token(), ct);

            TempData["SuccessMessage"] =
                "Order status updated.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage(new
        {
            Status,
            Search
        });
    }

    public async Task<IActionResult> OnPostCreateShipmentAsync(
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.PostAsync(
                $"api/admin/orders/{OrderId}/shipment",
                new
                {
                    ShippingMethodId,
                    Notes = ShipmentNotes
                },
                Token(), ct);

            TempData["SuccessMessage"] =
                "Shipment created successfully.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage(new { Status, Search });
    }

    public async Task<IActionResult> OnPostReviewRefundAsync(
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.PutAsync(
                $"api/admin/orders/refunds/{RefundId}",
                new
                {
                    Status = RefundStatus,
                    AdminNote
                },
                Token(), ct);

            TempData["SuccessMessage"] =
                "Refund request reviewed.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage(new { Status, Search });
    }

    private async Task LoadData(CancellationToken ct)
    {
        try
        {
            var token = Token();

            Statistics = await _api.GetAsync<OrderStatistics>(
                "api/admin/orders/statistics", token, ct);

            var query =
                $"api/admin/orders?page=1&pageSize=50";

            if (!string.IsNullOrWhiteSpace(Status))
                query += $"&status={Uri.EscapeDataString(Status)}";

            if (!string.IsNullOrWhiteSpace(Search))
                query += $"&search={Uri.EscapeDataString(Search)}";

            Result = await _api.GetAsync<OrderListResponse>(
                query, token, ct);

            ShippingMethods = await _api.GetAsync<
                List<ShippingMethodDto>>(
                "api/admin/orders/shipping-methods", token, ct);

            Refunds = await _api.GetAsync<List<RefundDto>>(
                "api/admin/orders/refunds?status=Pending",
                token, ct);
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private bool IsAdmin() =>
        !string.IsNullOrWhiteSpace(Token()) &&
        HttpContext.Session.GetString("UserRole") == "Admin";

    private string Token() =>
        HttpContext.Session.GetString("AuthToken") ?? "";
}

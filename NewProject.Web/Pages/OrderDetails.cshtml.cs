
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;
using NewProject.UI.Services;

namespace NewProject.UI.Pages.Admin;

public class OrderDetailsModel : PageModel
{
    private readonly AdminManagementApiClient _api;

    public OrderDetailsModel(AdminManagementApiClient api)
    {
        _api = api;
    }

    public JsonElement Order { get; set; }

    public async Task<IActionResult> OnGetAsync(
        int id,
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        if (id <= 0)
            return NotFound();

        try
        {
            Order = await _api.GetAsync<JsonElement>(
                $"api/admin/orders/{id}",
                Token(),
                ct);

            if (Order.ValueKind == JsonValueKind.Undefined ||
                Order.ValueKind == JsonValueKind.Null)
            {
                TempData["ErrorMessage"] = "Order not found.";
                return Redirect("/admin/orders");
            }

            return Page();
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return Redirect("/admin/orders");
        }
        catch (JsonException)
        {
            TempData["ErrorMessage"] =
                "Unable to read order details from the server.";

            return Redirect("/admin/orders");
        }
    }

    private string Token() =>
        HttpContext.Session.GetString("AuthToken") ?? "";

    private bool IsAdmin() =>
        !string.IsNullOrWhiteSpace(Token()) &&
        HttpContext.Session.GetString("UserRole") == "Admin";
}

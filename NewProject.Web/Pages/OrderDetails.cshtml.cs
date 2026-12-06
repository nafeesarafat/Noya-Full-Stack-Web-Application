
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

        try
        {
            Order = await _api.GetAsync<JsonElement>(
                $"api/admin/orders/{id}",
                Token(), ct);
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return Redirect("/admin/orders");
        }

        return Page();
    }

    private string Token() =>
        HttpContext.Session.GetString("AuthToken") ?? "";

    private bool IsAdmin() =>
        !string.IsNullOrWhiteSpace(Token()) &&
        HttpContext.Session.GetString("UserRole") == "Admin";
}

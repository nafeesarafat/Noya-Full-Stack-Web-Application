using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models.Admin;
using NewProject.UI.Services;

namespace NewProject.UI.Pages.Admin;

public class CustomerDetailsModel : PageModel
{
    private readonly AdminManagementApiClient _api;

    public CustomerDetailsModel(AdminManagementApiClient api)
    {
        _api = api;
    }

    public CustomerDetailResponse Result { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(
        int id,
        CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AuthToken");

        if (string.IsNullOrWhiteSpace(token) ||
            HttpContext.Session.GetString("UserRole") != "Admin")
        {
            return RedirectToPage("/LoginPage");
        }

        try
        {
            Result = await _api.GetAsync<CustomerDetailResponse>(
                $"api/admin/customers/{id}", token, ct);
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return Redirect("/admin/customers");
        }

        return Page();
    }
}

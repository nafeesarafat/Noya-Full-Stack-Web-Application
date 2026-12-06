
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class MySupportModel : PageModel
{
    private readonly ShoppingApiClient _api;

    public MySupportModel(ShoppingApiClient api)
    {
        _api = api;
    }

    public List<SupportMessageDto> Messages { get; set; } = [];

    public string? ErrorMessage { get; set; }

    private string? Token =>
        HttpContext.Session.GetString("AuthToken");

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
            return RedirectToPage("/LoginPage");

        var role = HttpContext.Session.GetString("UserRole");

        if (!string.Equals(
            role,
            "Customer",
            StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToPage("/Index");
        }

        try
        {
            Messages = await _api.GetMySupportMessagesAsync(
                Token!,
                ct);

            return Page();
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
            return Page();
        }
    }
}

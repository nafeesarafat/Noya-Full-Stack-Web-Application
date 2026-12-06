
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class ContactModel : PageModel
{
    private readonly ShoppingApiClient _api;

    public ContactModel(ShoppingApiClient api)
    {
        _api = api;
    }

    [BindProperty]
    public SupportContactInput Input { get; set; } = new();

    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnPostAsync(
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        try
        {
            Input.Type = "Contact";

            var token = HttpContext.Session.GetString(
                "AuthToken");

            await _api.SubmitContactAsync(
                Input, token, ct);

            TempData["ContactSuccess"] =
                "Your message has been submitted successfully.";

            return RedirectToPage("/Contact");
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
            return Page();
        }
    }
}

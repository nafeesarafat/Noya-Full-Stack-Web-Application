
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class AdminFaqModel : PageModel
{
    private readonly AdminManagementApiClient _api;

    public AdminFaqModel(AdminManagementApiClient api)
    {
        _api = api;
    }

    public List<FaqDto> Faqs { get; set; } = [];

    [BindProperty]
    public FaqInput Input { get; set; } = new();

    public string? ErrorMessage { get; set; }

    private string Token =>
        HttpContext.Session.GetString("AuthToken") ?? "";

    private bool IsAdmin =>
        !string.IsNullOrWhiteSpace(Token) &&
        HttpContext.Session.GetString("UserRole") == "Admin";

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        if (!IsAdmin)
            return RedirectToPage("/LoginPage");

        await LoadAsync(ct);

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(
        CancellationToken ct)
    {
        if (!IsAdmin)
            return RedirectToPage("/LoginPage");

        if (!ModelState.IsValid)
        {
            await LoadAsync(ct);
            return Page();
        }

        try
        {
            if (Input.Id > 0)
            {
                await _api.PutAsync(
                    $"api/admin/faqs/{Input.Id}",
                    Input,
                    Token,
                    ct);

                TempData["SuccessMessage"] =
                    "FAQ updated successfully.";
            }
            else
            {
                await _api.PostAsync(
                    "api/admin/faqs",
                    Input,
                    Token,
                    ct);

                TempData["SuccessMessage"] =
                    "FAQ created successfully.";
            }

            return RedirectToPage();
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
            await LoadAsync(ct);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(
        int id,
        CancellationToken ct)
    {
        if (!IsAdmin)
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.DeleteAsync(
                $"api/admin/faqs/{id}",
                Token,
                ct);

            TempData["SuccessMessage"] =
                "FAQ deleted successfully.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage();
    }

    private async Task LoadAsync(
        CancellationToken ct)
    {
        try
        {
            Faqs = await _api.GetAsync<List<FaqDto>>(
                "api/admin/faqs",
                Token,
                ct);
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}

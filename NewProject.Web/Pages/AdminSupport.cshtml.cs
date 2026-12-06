
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class AdminSupportModel : PageModel
{
    private readonly AdminManagementApiClient _api;

    public AdminSupportModel(AdminManagementApiClient api)
    {
        _api = api;
    }

    public SupportMessageListDto Result { get; set; } = new();

    [BindProperty]
    public int MessageId { get; set; }

    [BindProperty]
    public string Reply { get; set; } = "";

    [BindProperty]
    public string NewStatus { get; set; } = "";

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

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

        await LoadMessagesAsync(ct);

        return Page();
    }

    public async Task<IActionResult> OnPostReplyAsync(
        CancellationToken ct)
    {
        if (!IsAdmin)
            return RedirectToPage("/LoginPage");

        if (MessageId <= 0 ||
            string.IsNullOrWhiteSpace(Reply))
        {
            TempData["ErrorMessage"] =
                "A valid message and reply are required.";

            return RedirectToPage(new { Status });
        }

        try
        {
            await _api.PutAsync(
                $"api/admin/support/{MessageId}/reply",
                new { Reply },
                Token,
                ct);

            TempData["SuccessMessage"] =
                "Reply saved successfully.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage(new { Status });
    }

    public async Task<IActionResult> OnPostStatusAsync(
        CancellationToken ct)
    {
        if (!IsAdmin)
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.PutAsync(
                $"api/admin/support/{MessageId}/status",
                new { Status = NewStatus },
                Token,
                ct);

            TempData["SuccessMessage"] =
                "Message status updated.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage(new { Status });
    }

    private async Task LoadMessagesAsync(
        CancellationToken ct)
    {
        try
        {
            var url = "api/admin/support?page=1&pageSize=100";

            if (!string.IsNullOrWhiteSpace(Status))
            {
                url += "&status=" +
                    Uri.EscapeDataString(Status);
            }

            Result = await _api.GetAsync<SupportMessageListDto>(
                url,
                Token,
                ct);
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}

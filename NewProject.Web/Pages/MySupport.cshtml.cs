
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class MySupportModel : PageModel
{
    private readonly ShoppingApiClient _api;
    private readonly ILogger<MySupportModel> _logger;

    public MySupportModel(
        ShoppingApiClient api,
        ILogger<MySupportModel> logger)
    {
        _api = api;
        _logger = logger;
    }

    public SupportConversationDto? Conversation { get; set; }

    [BindProperty]
    [Required, StringLength(4000)]
    public string ReplyContent { get; set; } = "";

    public string? ErrorMessage { get; set; }

    public string? SuccessMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var access = GetCustomerToken();
        if (access == null)
            return RedirectToPage("/LoginPage");

        SuccessMessage = TempData["SupportReplySuccess"] as string;
        await LoadConversationAsync(access, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostReplyAsync(CancellationToken ct)
    {
        var access = GetCustomerToken();
        if (access == null)
            return RedirectToPage("/LoginPage");

        if (string.IsNullOrWhiteSpace(ReplyContent))
            ModelState.AddModelError(nameof(ReplyContent), "Please enter a message.");

        if (!ModelState.IsValid)
        {
            await LoadConversationAsync(access, ct);
            return Page();
        }

        try
        {
            await _api.SendSupportChatMessageAsync(
                ReplyContent.Trim(), access, ct);

            TempData["SupportReplySuccess"] = "Your reply has been sent.";
            return RedirectToPage();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Unable to send customer support reply.");
            ErrorMessage = "Unable to send your reply. Please try again.";
            await LoadConversationAsync(access, ct);
            return Page();
        }
    }

    private string? GetCustomerToken()
    {
        var token = HttpContext.Session.GetString("AuthToken");
        var role = HttpContext.Session.GetString("UserRole");

        if (string.IsNullOrWhiteSpace(token))
            return null;

        if (!string.Equals(role, "Customer", StringComparison.OrdinalIgnoreCase))
            return null;

        return token;
    }

    private async Task LoadConversationAsync(
        string token,
        CancellationToken ct)
    {
        try
        {
            Conversation = await _api.GetSupportChatAsync(token, ct);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Unable to load support conversation.");
            ErrorMessage =
                "Unable to load your support conversation. Please try again later.";
        }
    }
}

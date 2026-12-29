
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

[IgnoreAntiforgeryToken]
public class AdminSupportModel : PageModel
{
    private readonly AdminManagementApiClient _api;

    public AdminSupportModel(AdminManagementApiClient api)
    {
        _api = api;
    }

    public SupportConversationListDto Result { get; set; } = new();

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

        try
        {
            Result = await _api.GetAsync<SupportConversationListDto>(
                "api/admin/support/chat",
                Token,
                ct);
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
        }

        return Page();
    }

    // GET ONE CONVERSATION

    public async Task<IActionResult> OnGetConversationAsync(
        int id,
        CancellationToken ct)
    {
        if (!IsAdmin)
            return Unauthorized();

        if (id <= 0)
            return BadRequest();

        try
        {
            var result =
                await _api.GetAsync<SupportConversationDto>(
                    $"api/admin/support/chat/{id}",
                    Token,
                    ct);

            return new JsonResult(result);
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(502, new
            {
                message = ex.Message
            });
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(
        int id,
        CancellationToken ct)
    {
        if (!IsAdmin)
            return Unauthorized();

        if (id <= 0)
            return BadRequest(new { message = "Invalid conversation." });

        try
        {
            await _api.DeleteAsync(
                $"api/admin/support/chat/{id}",
                Token,
                ct);

            return new JsonResult(new
            {
                success = true,
                message = "Conversation deleted."
            });
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(502, new { message = ex.Message });
        }
    }

    // ADMIN REPLY

    public async Task<IActionResult> OnPostReplyAsync(
        int id,
        [FromBody] SendSupportChatMessageDto request,
        CancellationToken ct)
    {
        if (!IsAdmin)
            return Unauthorized();

        if (id <= 0 ||
            string.IsNullOrWhiteSpace(request.Content))
        {
            return BadRequest(new
            {
                message = "Please enter a message."
            });
        }

        try
        {
            await _api.PostAsync(
                $"api/admin/support/chat/{id}/reply",
                request,
                Token,
                ct);

            return new JsonResult(new
            {
                success = true,
                message = "Reply sent successfully."
            });
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(502, new
            {
                message = ex.Message
            });
        }
    }

    // REFRESH INBOX

    public async Task<IActionResult> OnGetInboxAsync(
        CancellationToken ct)
    {
        if (!IsAdmin)
            return Unauthorized();

        try
        {
            var result =
                await _api.GetAsync<SupportConversationListDto>(
                    "api/admin/support/chat",
                    Token,
                    ct);

            return new JsonResult(result);
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(502, new
            {
                message = ex.Message
            });
        }
    }
    // =========================================
    // SIDEBAR SUPPORT UNREAD COUNT
    // =========================================

    public async Task<IActionResult> OnGetUnreadAsync(
        CancellationToken ct)
    {
        if (!IsAdmin)
            return Unauthorized();

        try
        {
            var result =
                await _api.GetAsync<SupportConversationListDto>(
                    "api/admin/support/chat",
                    Token,
                    ct);

            return new JsonResult(new
            {
                unread = result.Unread
            });
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(502, new
            {
                message = ex.Message
            });
        }
    }
}


using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

[IgnoreAntiforgeryToken]
public class SupportWidgetModel : PageModel
{
    private readonly ShoppingApiClient _api;

    public SupportWidgetModel(ShoppingApiClient api)
    {
        _api = api;
    }

    private string? Token =>
        HttpContext.Session.GetString("AuthToken");

    public async Task<IActionResult> OnGetMessagesAsync(
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
            return Unauthorized();

        try
        {
            var result = await _api.GetSupportChatAsync(
                Token, ct);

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

    public async Task<IActionResult> OnPostSendAsync(
        [FromBody] SendSupportChatMessageDto? request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request?.Content))
            return BadRequest(new
            {
                message = "Please enter a message."
            });

        try
        {
            var result =
                await _api.SendSupportChatMessageAsync(
                    request.Content, Token, ct);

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

    public async Task<IActionResult> OnGetUnreadAsync(
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
            return new JsonResult(new { count = 0 });

        try
        {
            var count =
                await _api.GetMessengerUnreadCountAsync(
                    Token, ct);

            return new JsonResult(new { count });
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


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

    public async Task<IActionResult> OnGetUnreadAsync(
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
            return new JsonResult(new { count = 0 });

        try
        {
            var count = await _api.GetSupportUnreadCountAsync(
                Token, ct);

            return new JsonResult(new { count });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502);
        }
    }

    public async Task<IActionResult> OnGetMessagesAsync(
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
            return Unauthorized();

        try
        {
            var messages = await _api.GetMySupportMessagesAsync(
                Token, ct);

            return new JsonResult(messages);
        }
        catch (HttpRequestException)
        {
            return StatusCode(502);
        }
    }

    public async Task<IActionResult> OnPostSendAsync(
        [FromBody] SupportContactInput input,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(new
            {
                message = "Please complete all required fields."
            });

        try
        {
            input.Type = "Support";

            await _api.SubmitContactAsync(
                input, Token, ct);

            return new JsonResult(new
            {
                success = true,
                message = "Your message has been sent successfully."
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

    public async Task<IActionResult> OnPostReadAsync(
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
            return Unauthorized();

        try
        {
            await _api.MarkSupportNotificationsReadAsync(
                Token, ct);

            return new JsonResult(new { success = true });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502);
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class NotificationsModel : PageModel
{
    private readonly NotificationApiClient _api;

    public NotificationsModel(NotificationApiClient api)
    {
        _api = api;
    }

    public List<NotificationDto> Notifications { get; set; } = [];

    public int UnreadCount { get; set; }

    public bool IsAdmin { get; set; }

    public string? ErrorMessage { get; set; }

    private string? Token =>
        HttpContext.Session.GetString("AuthToken");

    private bool IsAuthorizedRole()
    {
        var role = HttpContext.Session.GetString("UserRole");

        IsAdmin = string.Equals(
            role, "Admin",
            StringComparison.OrdinalIgnoreCase);

        return IsAdmin ||
            string.Equals(
                role, "Customer",
                StringComparison.OrdinalIgnoreCase);
    }

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        if (!IsAuthorizedRole() ||
            string.IsNullOrWhiteSpace(Token))
        {
            return RedirectToPage("/LoginPage");
        }

        await LoadNotifications(ct);

        return Page();
    }

    private async Task LoadNotifications(
        CancellationToken ct)
    {
        try
        {
            var result = await _api.GetAsync(
                Token!,
                IsAdmin,
                false,
                1,
                50,
                ct);

            Notifications = result.Notifications;
            UnreadCount = result.UnreadCount;
        }
        catch (HttpRequestException)
        {
            ErrorMessage =
                "Unable to load notifications. Please try again.";
        }
    }

    public string? GetActionDestination(NotificationDto item) =>
        ResolveSafeRedirectUrl(
            item.ActionUrl,
            IsAdmin,
            item.ReferenceType,
            item.ReferenceId);

    public string? GetCardHref(NotificationDto item)
    {
        var destination = GetActionDestination(item);
        if (string.IsNullOrEmpty(destination))
            return null;

        // Unread actionable notifications go through the Open handler so they are
        // verified for ownership, marked as read, and redirected via LocalRedirect.
        // Already-read notifications link directly to avoid unnecessary API calls.
        return item.IsRead
            ? destination
            : $"/notifications?handler=Open&id={item.Id}";
    }

    public async Task<IActionResult> OnGetOpenAsync(
        int id,
        CancellationToken ct)
    {
        if (!IsAuthorizedRole() ||
            string.IsNullOrWhiteSpace(Token))
        {
            return RedirectToPage("/LoginPage");
        }

        if (id <= 0)
            return RedirectToPage();

        try
        {
            var notification = await _api.GetByIdAsync(
                Token!, IsAdmin, id, ct);

            if (notification == null)
                return RedirectToPage();

            var destination = ResolveSafeRedirectUrl(
                notification.ActionUrl,
                IsAdmin,
                notification.ReferenceType,
                notification.ReferenceId);

            if (!notification.IsRead)
            {
                await _api.MarkAsReadAsync(
                    Token!, IsAdmin, id, ct);
            }

            if (string.IsNullOrEmpty(destination) ||
                !Url.IsLocalUrl(destination))
            {
                return RedirectToPage();
            }

            return LocalRedirect(destination);
        }
        catch (HttpRequestException)
        {
            return RedirectToPage();
        }
    }

    public static string? ResolveSafeRedirectUrl(
        string? actionUrl,
        bool isAdmin,
        string? referenceType = null,
        int? referenceId = null)
    {
        if (IsSafeLocalDestination(actionUrl, isAdmin, out var safeUrl))
            return safeUrl;

        // Safe fallback for legacy records created before ActionUrl was populated.
        if (referenceId is > 0 && !string.IsNullOrWhiteSpace(referenceType))
        {
            var refType = referenceType.Trim().ToLowerInvariant();

            if (isAdmin)
            {
                return refType switch
                {
                    "order" => $"/admin/orders/details/{referenceId.Value}",
                    "supportconversation" => $"/admin/support?conversationId={referenceId.Value}",
                    "product" => $"/products/form/{referenceId.Value}",
                    _ => null
                };
            }

            return refType switch
            {
                "order" => $"/my-orders/{referenceId.Value}",
                "shipment" => $"/my-orders/{referenceId.Value}",
                "supportconversation" => "/my-support",
                _ => null
            };
        }

        return null;
    }

    private static bool IsSafeLocalDestination(
        string? rawUrl,
        bool isAdmin,
        out string safeUrl)
    {
        safeUrl = "";

        if (string.IsNullOrWhiteSpace(rawUrl))
            return false;

        var trimmed = rawUrl.Trim();

        // Reject control characters, backslashes, and non-relative or protocol-relative URLs.
        if (!trimmed.StartsWith('/') ||
            trimmed.StartsWith("//", StringComparison.Ordinal) ||
            trimmed.Contains('\\') ||
            trimmed.Contains('\r') ||
            trimmed.Contains('\n') ||
            trimmed.Contains('\0'))
        {
            return false;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Relative, out _))
            return false;

        var pathEnd = trimmed.IndexOfAny(['?', '#']);
        var path = (pathEnd >= 0 ? trimmed[..pathEnd] : trimmed)
            .ToLowerInvariant();

        bool allowed;

        if (isAdmin)
        {
            allowed =
                MatchesPath(path, "/admin/orders") ||
                MatchesPath(path, "/admin/support") ||
                MatchesPath(path, "/admin/inventory") ||
                MatchesPath(path, "/admin/customers") ||
                path == "/admin/profile" ||
                MatchesPath(path, "/products/form") ||
                path.StartsWith("/products/", StringComparison.Ordinal) ||
                path == "/dashboard";
        }
        else
        {
            allowed =
                MatchesPath(path, "/my-orders") ||
                path == "/my-support" ||
                (path.StartsWith("/products/", StringComparison.Ordinal) &&
                 !MatchesPath(path, "/products/form"));
        }

        if (!allowed)
            return false;

        safeUrl = trimmed;
        return true;
    }

    private static bool MatchesPath(string path, string prefix) =>
        path == prefix || path.StartsWith(prefix + "/", StringComparison.Ordinal);

    public async Task<IActionResult> OnPostReadAsync(
        int id,
        CancellationToken ct)
    {
        if (!IsAuthorizedRole() ||
            string.IsNullOrWhiteSpace(Token))
            return Unauthorized();

        await _api.MarkAsReadAsync(
            Token!, IsAdmin, id, ct);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReadAllAsync(
        CancellationToken ct)
    {
        if (!IsAuthorizedRole() ||
            string.IsNullOrWhiteSpace(Token))
            return Unauthorized();

        await _api.MarkAllAsReadAsync(
            Token!, IsAdmin, ct);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(
        int id,
        CancellationToken ct)
    {
        if (!IsAuthorizedRole() ||
            string.IsNullOrWhiteSpace(Token))
            return Unauthorized();

        await _api.DeleteAsync(
            Token!, IsAdmin, id, ct);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteReadAsync(
        CancellationToken ct)
    {
        if (!IsAuthorizedRole() ||
            string.IsNullOrWhiteSpace(Token))
            return Unauthorized();

        await _api.DeleteReadAsync(
            Token!, IsAdmin, ct);

        return RedirectToPage();
    }

    // =========================================
    // ADMIN SIDEBAR NOTIFICATION PANEL (JSON)
    // =========================================

    private bool IsAdminSession()
    {
        var role = HttpContext.Session.GetString("UserRole");

        return !string.IsNullOrWhiteSpace(Token) &&
            string.Equals(
                role, "Admin",
                StringComparison.OrdinalIgnoreCase);
    }

    public async Task<IActionResult> OnGetPanelAsync(
        bool unreadOnly = false,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!IsAdminSession())
            return Unauthorized();

        try
        {
            var result = await _api.GetAsync(
                Token!,
                isAdmin: true,
                unreadOnly: unreadOnly,
                page: 1,
                pageSize: Math.Clamp(pageSize, 1, 50),
                ct: ct);

            var notifications = result.Notifications
                .Select(n => new
                {
                    id = n.Id,
                    userId = n.UserId,
                    title = n.Title,
                    message = n.Message,
                    type = n.Type,
                    actionUrl = ResolveSafeRedirectUrl(
                        n.ActionUrl,
                        isAdmin: true,
                        n.ReferenceType,
                        n.ReferenceId),
                    referenceId = n.ReferenceId,
                    referenceType = n.ReferenceType,
                    isRead = n.IsRead,
                    createdAtUtc = n.CreatedAtUtc
                })
                .ToList();

            return new JsonResult(new
            {
                unreadCount = result.UnreadCount,
                notifications
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new
            {
                message = "Unable to load notifications."
            });
        }
    }

    public async Task<IActionResult> OnGetUnreadCountAsync(
        CancellationToken ct = default)
    {
        if (!IsAdminSession())
            return Unauthorized();

        try
        {
            var count = await _api.GetUnreadCountAsync(
                Token!,
                isAdmin: true,
                ct: ct);

            return new JsonResult(new { unreadCount = count });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new
            {
                message = "Unable to load unread count."
            });
        }
    }

    public async Task<IActionResult> OnPostReadJsonAsync(
        int id,
        CancellationToken ct = default)
    {
        if (!IsAdminSession())
            return Unauthorized();

        if (id <= 0)
            return BadRequest(new { message = "Invalid notification ID." });

        try
        {
            await _api.MarkAsReadAsync(Token!, isAdmin: true, id, ct);

            var unreadCount = await _api.GetUnreadCountAsync(
                Token!, isAdmin: true, ct);

            return new JsonResult(new { success = true, unreadCount });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new
            {
                message = "Unable to mark notification as read."
            });
        }
    }

    public async Task<IActionResult> OnPostReadAllJsonAsync(
        CancellationToken ct = default)
    {
        if (!IsAdminSession())
            return Unauthorized();

        try
        {
            await _api.MarkAllAsReadAsync(Token!, isAdmin: true, ct);

            return new JsonResult(new { success = true, unreadCount = 0 });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new
            {
                message = "Unable to mark notifications as read."
            });
        }
    }

    public async Task<IActionResult> OnPostDeleteJsonAsync(
        int id,
        CancellationToken ct = default)
    {
        if (!IsAdminSession())
            return Unauthorized();

        if (id <= 0)
            return BadRequest(new { message = "Invalid notification ID." });

        try
        {
            await _api.DeleteAsync(Token!, isAdmin: true, id, ct);

            var unreadCount = await _api.GetUnreadCountAsync(
                Token!, isAdmin: true, ct);

            return new JsonResult(new { success = true, unreadCount });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new
            {
                message = "Unable to delete notification."
            });
        }
    }

    public async Task<IActionResult> OnPostDeleteReadJsonAsync(
        CancellationToken ct = default)
    {
        if (!IsAdminSession())
            return Unauthorized();

        try
        {
            await _api.DeleteReadAsync(Token!, isAdmin: true, ct);

            var unreadCount = await _api.GetUnreadCountAsync(
                Token!, isAdmin: true, ct);

            return new JsonResult(new { success = true, unreadCount });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new
            {
                message = "Unable to clear read notifications."
            });
        }
    }
}
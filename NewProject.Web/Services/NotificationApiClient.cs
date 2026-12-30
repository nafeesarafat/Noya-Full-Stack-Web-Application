using System.Net.Http.Headers;
using System.Net.Http.Json;
using NewProject.UI.Models;

namespace NewProject.UI.Services;

public class NotificationApiClient
{
    private readonly HttpClient _http;

    public NotificationApiClient(HttpClient http)
    {
        _http = http;
    }

    private static HttpRequestMessage Create(
        HttpMethod method,
        string url,
        string token)
    {
        var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return request;
    }

    private string BasePath(bool isAdmin) =>
        isAdmin
            ? "api/admin/notifications"
            : "api/notifications";

    public async Task<NotificationListResponse> GetAsync(
        string token,
        bool isAdmin,
        bool unreadOnly = false,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default)
    {
        var url = $"{BasePath(isAdmin)}?unreadOnly={unreadOnly}&page={page}&pageSize={pageSize}";

        using var request = Create(
            HttpMethod.Get, url, token);

        using var response = await _http.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<NotificationListResponse>(
                cancellationToken: ct)
            ?? new NotificationListResponse();
    }

    public async Task<NotificationDto?> GetByIdAsync(
        string token,
        bool isAdmin,
        int id,
        CancellationToken ct = default)
    {
        using var request = Create(
            HttpMethod.Get,
            $"{BasePath(isAdmin)}/{id}",
            token);

        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<NotificationDto>(
                cancellationToken: ct);
    }

    public async Task<int> GetUnreadCountAsync(
        string token,
        bool isAdmin,
        CancellationToken ct = default)
    {
        using var request = Create(
            HttpMethod.Get,
            $"{BasePath(isAdmin)}/unread-count",
            token);

        using var response = await _http.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<UnreadCountResponse>(
                cancellationToken: ct);

        return result?.Count ?? 0;
    }

    private sealed class UnreadCountResponse
    {
        public int Count { get; set; }
    }

    public async Task MarkAsReadAsync(
        string token,
        bool isAdmin,
        int id,
        CancellationToken ct = default)
    {
        using var request = Create(
            HttpMethod.Put,
            $"{BasePath(isAdmin)}/{id}/read",
            token);

        using var response = await _http.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();
    }

    public async Task MarkAllAsReadAsync(
        string token,
        bool isAdmin,
        CancellationToken ct = default)
    {
        using var request = Create(
            HttpMethod.Put,
            $"{BasePath(isAdmin)}/read-all",
            token);

        using var response = await _http.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteAsync(
        string token,
        bool isAdmin,
        int id,
        CancellationToken ct = default)
    {
        using var request = Create(
            HttpMethod.Delete,
            $"{BasePath(isAdmin)}/{id}",
            token);

        using var response = await _http.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteReadAsync(
        string token,
        bool isAdmin,
        CancellationToken ct = default)
    {
        using var request = Create(
            HttpMethod.Delete,
            $"{BasePath(isAdmin)}/read",
            token);

        using var response = await _http.SendAsync(request, ct);

        response.EnsureSuccessStatusCode();
    }
}

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace NewProject.UI.Services;

public class AdminManagementApiClient
{
    private readonly HttpClient _http;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

    public AdminManagementApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<T> GetAsync<T>(
        string url,
        string token,
        CancellationToken ct = default)
    {
        using var request = Create(HttpMethod.Get, url, token);

        using var response = await _http.SendAsync(request, ct);

        await EnsureSuccess(response, ct);

        return (await response.Content.ReadFromJsonAsync<T>(
            JsonOptions, ct))!;
    }

    public async Task PostAsync<T>(
        string url,
        T data,
        string token,
        CancellationToken ct = default)
    {
        using var request = Create(HttpMethod.Post, url, token);

        request.Content = JsonContent.Create(data);

        using var response = await _http.SendAsync(request, ct);

        await EnsureSuccess(response, ct);
    }

    public async Task<TResult> PostAsync<T, TResult>(
        string url,
        T data,
        string token,
        CancellationToken ct = default)
    {
        using var request = Create(HttpMethod.Post, url, token);

        request.Content = JsonContent.Create(data);

        using var response = await _http.SendAsync(request, ct);

        await EnsureSuccess(response, ct);

        return (await response.Content.ReadFromJsonAsync<TResult>(
            JsonOptions, ct))!;
    }

    public async Task PutAsync<T>(
        string url,
        T data,
        string token,
        CancellationToken ct = default)
    {
        using var request = Create(HttpMethod.Put, url, token);

        request.Content = JsonContent.Create(data);

        using var response = await _http.SendAsync(request, ct);

        await EnsureSuccess(response, ct);
    }

    public async Task DeleteAsync(
        string url,
        string token,
        CancellationToken ct = default)
    {
        using var request = Create(HttpMethod.Delete, url, token);

        using var response = await _http.SendAsync(request, ct);

        await EnsureSuccess(response, ct);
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

    private static async Task EnsureSuccess(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var message =
            $"API request failed ({(int)response.StatusCode}).";

        try
        {
            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync(ct));

            if (document.RootElement.TryGetProperty(
                "message", out var value))
            {
                message = value.GetString() ?? message;
            }
        }
        catch
        {
            // Use the HTTP status message.
        }

        throw new HttpRequestException(
            message, null, response.StatusCode);
    }
}


using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using System.Globalization;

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


    // new method for multipart/form-data PUT request
    public async Task<TResult> PutMultipartAsync<TResult>(
        string url,
        string fullName,
        string? phoneNumber,
        DateTime? dateOfBirth,
        string? gender,
        IFormFile? profileImage,
        string token,
        CancellationToken ct = default)
    {
        using var content = new MultipartFormDataContent();

        content.Add(
            new StringContent(fullName),
            "FullName");

        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            content.Add(
                new StringContent(phoneNumber),
                "PhoneNumber");
        }

        if (dateOfBirth.HasValue)
        {
            content.Add(
                new StringContent(
                    dateOfBirth.Value.ToString(
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture)),
                "DateOfBirth");
        }

        if (!string.IsNullOrWhiteSpace(gender))
        {
            content.Add(
                new StringContent(gender),
                "Gender");
        }

        if (profileImage != null && profileImage.Length > 0)
        {
            var stream = profileImage.OpenReadStream();
            var fileContent = new StreamContent(stream);

            fileContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue(
                    profileImage.ContentType);

            content.Add(
                fileContent,
                "ProfileImage",
                profileImage.FileName);
        }

        using var request = Create(HttpMethod.Put, url, token);

        request.Content = content;

        using var response = await _http.SendAsync(request, ct);

        await EnsureSuccess(response, ct);

        return (await response.Content.ReadFromJsonAsync<TResult>(
            JsonOptions, ct))!;
    }

}

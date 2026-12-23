
using NewProject.Ui.Models.Admin;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace NewProject.UI.Services;

public class AdminDashboardApiClient
{
    private readonly HttpClient _http;

    public AdminDashboardApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<DashboardData> GetDashboardAsync(
        string token,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/admin/dashboard");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", token);

        using var response = await _http.SendAsync(
            request, ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Dashboard API failed: {(int)response.StatusCode}",
                null,
                response.StatusCode);
        }

        return await response.Content
            .ReadFromJsonAsync<DashboardData>(
                cancellationToken: ct)
            ?? new DashboardData();
    }

    public async Task<InventorySummaryDto> GetInventorySummaryAsync(
        string token,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/admin/dashboard/inventory-summary");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", token);

        using var response = await _http.SendAsync(
            request, ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Inventory summary API failed: {(int)response.StatusCode}",
                null,
                response.StatusCode);
        }

        return await response.Content
            .ReadFromJsonAsync<InventorySummaryDto>(
                cancellationToken: ct)
            ?? new InventorySummaryDto();
    }

    public async Task<OrderAnalyticsData> GetOrderAnalyticsAsync(
        string token,
        CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/admin/dashboard/order-analytics");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        using var response = await _http.SendAsync(request, ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Order analytics API failed: {(int)response.StatusCode}",
                null,
                response.StatusCode);
        }

        try
        {
            return await response.Content
                .ReadFromJsonAsync<OrderAnalyticsData>(
                    cancellationToken: ct)
                ?? new OrderAnalyticsData();
        }
        catch (JsonException ex)
        {
            throw new HttpRequestException(
                "The order analytics API is returning an outdated response. Restart or redeploy NewProject.Api, then reload the dashboard.",
                ex);
        }
    }

}

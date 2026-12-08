using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using ATLAS.Desktop.Models;

namespace ATLAS.Desktop.Services;

public sealed class ApiDataService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public ApiDataService(Uri baseAddress)
    {
        _httpClient = new HttpClient
        {
            BaseAddress = baseAddress,
            Timeout = TimeSpan.FromSeconds(10)
        };
    }

    public async Task<DashboardSummary> GetDashboardSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            "api/v1/dashboard/summary",
            cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<DashboardSummary>(
                   JsonOptions,
                   cancellationToken)
               ?? throw new InvalidOperationException("The dashboard response was empty.");
    }

    public async Task<IReadOnlyList<UserListItem>> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            "api/v1/users?take=100",
            cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<UserListItem>>(
                   JsonOptions,
                   cancellationToken)
               ?? [];
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
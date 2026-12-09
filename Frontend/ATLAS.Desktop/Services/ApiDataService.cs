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

    public async Task<DashboardMetrics> GetDashboardMetricsAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetRequiredAsync<DashboardMetrics>(
            "api/v1/dashboard/summary",
            cancellationToken);
    }

    public async Task<IReadOnlyList<RecentActivityEntry>> GetRecentActivityAsync(
        int take = 8,
        CancellationToken cancellationToken = default)
    {
        return await GetRequiredAsync<List<RecentActivityEntry>>(
            $"api/v1/dashboard/recent-activity?take={Math.Clamp(take, 1, 25)}",
            cancellationToken);
    }

    public async Task<PagedUserList> GetUsersAsync(
        int page = 1,
        int pageSize = 25,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>
        {
            $"page={Math.Max(1, page)}",
            $"pageSize={Math.Clamp(pageSize, 1, 100)}"
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            query.Add($"search={Uri.EscapeDataString(search.Trim())}");
        }

        if (isActive.HasValue)
        {
            query.Add($"isActive={isActive.Value.ToString().ToLowerInvariant()}");
        }

        return await GetRequiredAsync<PagedUserList>(
            $"api/v1/users?{string.Join("&", query)}",
            cancellationToken);
    }

    public async Task<IReadOnlyList<BranchListItem>> GetBranchesAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetRequiredAsync<List<BranchListItem>>(
            "api/v1/organization/branches",
            cancellationToken);
    }

    private async Task<T> GetRequiredAsync<T>(
        string relativeUri,
        CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(
            relativeUri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>(
                   JsonOptions,
                   cancellationToken)
               ?? throw new InvalidOperationException(
                   $"The API returned an empty response for '{relativeUri}'.");
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
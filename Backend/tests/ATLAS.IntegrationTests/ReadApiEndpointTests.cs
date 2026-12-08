using System.Net;
using System.Net.Http.Json;
using ATLAS.Application.Dashboard;
using ATLAS.Application.Organization;
using ATLAS.Application.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace ATLAS.IntegrationTests;

public sealed class ReadApiEndpointTests
{
    [Fact]
    public async Task Dashboard_summary_returns_application_query_result()
    {
        using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            "/api/v1/dashboard/summary",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<DashboardSummary>(
            TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(24, result.TotalUsers);
        Assert.Equal(18, result.ActiveUsers);
        Assert.Equal(3, result.ActiveBranches);
    }

    [Fact]
    public async Task User_directory_preserves_pagination_and_filter_parameters()
    {
        using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            "/api/v1/users?page=3&pageSize=10&search=alex&isActive=true",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<PagedResult<UserSummary>>(
            TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(3, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(47, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal("alex", result.Items[0].Username);
    }

    [Fact]
    public async Task Branch_directory_returns_organization_records()
    {
        using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            "/api/v1/organization/branches",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<List<BranchSummary>>(
            TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal("HQ", result[0].Code);
        Assert.Equal(4, result[0].ActiveDepartmentCount);
    }

    private sealed class TestApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDashboardQueryService>();
                services.RemoveAll<IUserDirectoryService>();
                services.RemoveAll<IOrganizationQueryService>();

                services.AddSingleton<IDashboardQueryService>(new FakeDashboardQueryService());
                services.AddSingleton<IUserDirectoryService>(new FakeUserDirectoryService());
                services.AddSingleton<IOrganizationQueryService>(new FakeOrganizationQueryService());
            });
        }
    }

    private sealed class FakeDashboardQueryService : IDashboardQueryService
    {
        public Task<DashboardSummary> GetSummaryAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new DashboardSummary(24, 18, 3, 11, 7, 9));
        }

        public Task<IReadOnlyList<RecentActivityItem>> GetRecentActivityAsync(
            int take = 8,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<RecentActivityItem> result = [];
            return Task.FromResult(result);
        }
    }

    private sealed class FakeUserDirectoryService : IUserDirectoryService
    {
        public Task<PagedResult<UserSummary>> GetUsersAsync(
            UserDirectoryQuery query,
            CancellationToken cancellationToken = default)
        {
            var pageSize = Math.Clamp(query.PageSize, 1, 100);
            IReadOnlyList<UserSummary> users =
            [
                new UserSummary(12, "alex", "Alex Morgan", "alex@example.test", true, DateTime.UtcNow)
            ];

            return Task.FromResult(
                new PagedResult<UserSummary>(users, query.Page, pageSize, 47));
        }
    }

    private sealed class FakeOrganizationQueryService : IOrganizationQueryService
    {
        public Task<IReadOnlyList<BranchSummary>> GetBranchesAsync(
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<BranchSummary> branches =
            [
                new BranchSummary(1, "HQ", "Head Office", null, true, 4)
            ];

            return Task.FromResult(branches);
        }
    }
}
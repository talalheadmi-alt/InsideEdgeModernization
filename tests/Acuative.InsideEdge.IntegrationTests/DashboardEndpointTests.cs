using System.Net;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>Routes and the "Dashboard" View permission of /api/dashboard. Nothing here touches SQL Server.</summary>
[Collection(ApiCollection.Name)]
public sealed class DashboardEndpointTests
{
    private const string Base = "/api/dashboard";

    private readonly ApiFactory factory;

    public DashboardEndpointTests(ApiFactory factory)
    {
        this.factory = factory;
        factory.Permissions.Level = PermissionLevel.Update;
    }

    [Theory]
    [InlineData(Base)]
    [InlineData(Base + "/activity")]
    public void Each_route_is_a_get_guarded_by_dashboard_view(string pattern)
    {
        var endpoint = Assert.Single(
            factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>(),
            e => "/" + (e.RoutePattern.RawText ?? string.Empty).Trim('/') == pattern);

        Assert.Equal(["GET"], endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods);
        var requirement = Assert.Single(
            endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>().SelectMany(p => p.Requirements),
            r => r.GetType().Name == "PermissionRequirement");
        Assert.Equal(LegacyMenus.Dashboard, requirement.GetType().GetProperty("MenuName")!.GetValue(requirement));
        Assert.Equal(PermissionLevel.View, requirement.GetType().GetProperty("MinimumLevel")!.GetValue(requirement));
    }

    [Theory]
    [InlineData(Base)]
    [InlineData(Base + "/activity?from=2026-01-01&to=2026-12-31")]
    public async Task Anonymous_is_unauthorized_and_without_view_is_forbidden(string url)
    {
        var anonymous = await factory.CreateClient().GetAsync(new Uri(url, UriKind.Relative));
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        factory.Permissions.Level = PermissionLevel.None;
        try
        {
            var denied = await factory.CreateClientFor().GetAsync(new Uri(url, UriKind.Relative));
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }
}

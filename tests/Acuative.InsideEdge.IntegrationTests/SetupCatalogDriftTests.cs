using Acuative.InsideEdge.Application.Setup.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>Fails when SetupCatalog and the generated endpoint groups disagree.</summary>
[Collection(ApiCollection.Name)]
public sealed class SetupCatalogDriftTests(ApiFactory factory)
{
    private sealed record MappedEndpoint(string Pattern, IReadOnlyList<string> Methods, IReadOnlyList<string> Menus);

    private IReadOnlyList<MappedEndpoint> Endpoints()
    {
        var source = factory.Services.GetRequiredService<EndpointDataSource>();
        return source.Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => new MappedEndpoint(
                "/" + (e.RoutePattern.RawText ?? string.Empty).Trim('/'),
                e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.ToList() ?? [],
                PermissionMenus(e)))
            .ToList();
    }

    private static IReadOnlyList<string> PermissionMenus(Endpoint endpoint) =>
        endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>()
            .SelectMany(p => p.Requirements)
            .Where(r => r.GetType().Name == "PermissionRequirement")
            .Select(r => (string)r.GetType().GetProperty("MenuName")!.GetValue(r)!)
            .ToList();

    [Fact]
    public void Every_catalog_table_has_the_expected_endpoints_and_permission()
    {
        var endpoints = Endpoints();
        foreach (var table in SetupCatalog.Tables)
        {
            var prefix = "/api/" + table.Route;
            var own = endpoints.Where(e => e.Pattern == prefix || e.Pattern.StartsWith(prefix + "/{", StringComparison.Ordinal)).ToList();

            // A keyed endpoint of the table has only key parameters after the prefix; nested resources such as
            // /api/vendors/{vndrId}/contacts/{contactId} are other records and do not count.
            bool IsKeyOnly(string pattern) =>
                pattern[prefix.Length..].Split('/', StringSplitOptions.RemoveEmptyEntries).All(s => s.StartsWith('{') && s.EndsWith('}'));

            bool Has(string method, bool keyed) =>
                own.Any(e => e.Methods.Contains(method) && (keyed ? e.Pattern != prefix && IsKeyOnly(e.Pattern) : e.Pattern == prefix));

            Assert.True(Has("GET", keyed: false), $"{table.Route}: GET list is missing.");
            Assert.True(Has("GET", keyed: true), $"{table.Route}: GET by key is missing.");
            Assert.True(Has("POST", keyed: false), $"{table.Route}: POST is missing.");
            Assert.Equal(table.CanUpdate, Has("PUT", keyed: true));
            Assert.Equal(table.DeleteMode != SetupDeleteMode.None, Has("DELETE", keyed: true));
            Assert.All(own, e => Assert.Equal([table.MenuName], e.Menus));
        }
    }

    [Fact]
    public void Every_permission_protected_endpoint_belongs_to_a_catalog_table()
    {
        var menus = Endpoints().SelectMany(e => e.Menus).Distinct(StringComparer.OrdinalIgnoreCase);
        Assert.All(menus, menu => Assert.NotNull(SetupCatalog.RouteForMenu(menu)));
    }
}

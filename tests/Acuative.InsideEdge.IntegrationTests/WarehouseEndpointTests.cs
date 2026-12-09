using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acuative.InsideEdge.Application.Identity;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>Routes, permissions and validation of /api/warehouses and /api/warehouse-bins that need no database.</summary>
[Collection(ApiCollection.Name)]
public sealed class WarehouseEndpointTests(ApiFactory factory)
{
    private IReadOnlyList<(string Pattern, IReadOnlyList<string> Methods, IReadOnlyList<string> Menus)> Endpoints(string prefix) =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => (
                Pattern: "/" + (e.RoutePattern.RawText ?? string.Empty).Trim('/'),
                Methods: (IReadOnlyList<string>)(e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.ToList() ?? []),
                Menus: (IReadOnlyList<string>)e.Metadata.GetOrderedMetadata<AuthorizationPolicy>()
                    .SelectMany(p => p.Requirements)
                    .Where(r => r.GetType().Name == "PermissionRequirement")
                    .Select(r => (string)r.GetType().GetProperty("MenuName")!.GetValue(r)!)
                    .ToList()))
            .Where(e => e.Pattern.StartsWith(prefix, StringComparison.Ordinal))
            .ToList();

    [Fact]
    public void Warehouses_have_no_delete_and_every_route_needs_the_warehouse_permission()
    {
        var endpoints = Endpoints("/api/warehouses");

        Assert.DoesNotContain(endpoints, e => e.Methods.Contains("DELETE"));
        Assert.All(endpoints, e => Assert.Equal([LegacyMenus.Warehouse], e.Menus));
        var patterns = endpoints.Select(e => e.Pattern).ToHashSet(StringComparer.Ordinal);
        Assert.Contains("/api/warehouses/{whseId:int}/sub-warehouses", patterns);
        Assert.Contains("/api/warehouses/lookups/parent-warehouses", patterns);
        Assert.Contains("/api/warehouses/lookups/employees", patterns);
        Assert.Contains("/api/warehouses/lookups/countries", patterns);
        Assert.Contains("/api/warehouses/lookups/states", patterns);
    }

    [Fact]
    public void Warehouse_bins_have_no_delete_and_a_tinyint_upright()
    {
        var endpoints = Endpoints("/api/warehouse-bins");

        Assert.DoesNotContain(endpoints, e => e.Methods.Contains("DELETE"));
        Assert.All(endpoints, e => Assert.Equal([LegacyMenus.WhseBin], e.Menus));
        var keyed = endpoints.Where(e => e.Pattern.Contains("{rack}", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, keyed.Count);
        Assert.All(keyed, e => Assert.Equal("/api/warehouse-bins/{whseId:int}/{rack}/{upright:int:range(0,255)}/{shelf}", e.Pattern));
        var patterns = endpoints.Select(e => e.Pattern).ToHashSet(StringComparer.Ordinal);
        foreach (var lookup in new[] { "warehouses", "racks", "uprights", "shelves", "bin-locations" })
        {
            Assert.Contains($"/api/warehouse-bins/lookups/{lookup}", patterns);
        }
    }

    [Fact]
    public async Task An_upright_outside_0_to_255_does_not_match_a_route()
    {
        var response = await factory.CreateClientFor().GetAsync("/api/warehouse-bins/1/A/300/B");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_of_a_warehouse_bin_is_not_allowed()
    {
        var response = await factory.CreateClientFor().DeleteAsync("/api/warehouse-bins/1/A/3/B");
        // No DELETE endpoint is mapped (the API answers 404 or 405 depending on the fallback routes).
        Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, response.StatusCode.ToString());
    }

    [Fact]
    public async Task An_invalid_warehouse_returns_camel_case_field_errors_before_any_database_read()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/warehouses", new { whseDesc = "A<B", depotInd = "X" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation.failed", json.GetProperty("code").GetString());
        var errors = json.GetProperty("errors");
        Assert.Equal("Do not use the characters < or >.", errors.GetProperty("whseDesc")[0].GetString());
        Assert.Equal("Location is required.", errors.GetProperty("whseLocation")[0].GetString());
        Assert.Equal("Use Y or N.", errors.GetProperty("depotInd")[0].GetString());
        Assert.True(errors.TryGetProperty("whseCountry", out _));
    }

    [Fact]
    public async Task Warehouse_writes_need_update_permission()
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            var response = await factory.CreateClientFor().PostAsJsonAsync("/api/warehouses", new { });
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }
}

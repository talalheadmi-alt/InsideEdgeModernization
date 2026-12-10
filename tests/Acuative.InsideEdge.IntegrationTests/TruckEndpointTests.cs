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

/// <summary>Routes, permissions and validation of /api/trucks that need no database.</summary>
[Collection(ApiCollection.Name)]
public sealed class TruckEndpointTests(ApiFactory factory)
{
    private sealed record Mapped(string Pattern, IReadOnlyList<string> Methods, IReadOnlyList<(string Menu, string? Operation)> Permissions);

    private IReadOnlyList<Mapped> Endpoints() =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => new Mapped(
                "/" + (e.RoutePattern.RawText ?? string.Empty).Trim('/'),
                e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.ToList() ?? [],
                e.Metadata.GetOrderedMetadata<AuthorizationPolicy>()
                    .SelectMany(p => p.Requirements)
                    .Where(r => r.GetType().Name == "PermissionRequirement")
                    .Select(r => ((string)r.GetType().GetProperty("MenuName")!.GetValue(r)!, (string?)r.GetType().GetProperty("OperationName")!.GetValue(r)))
                    .ToList()))
            .Where(e => e.Pattern.StartsWith("/api/trucks", StringComparison.Ordinal))
            .ToList();

    [Fact]
    public void A_truck_has_no_delete_and_every_route_needs_the_trucks_menu()
    {
        var endpoints = Endpoints();

        Assert.DoesNotContain(endpoints, e => e.Pattern == "/api/trucks/{truckId:int}" && e.Methods.Contains("DELETE"));
        Assert.All(endpoints, e => Assert.Equal(LegacyMenus.Truck, Assert.Single(e.Permissions).Menu));
        var patterns = endpoints.Select(e => e.Pattern).ToHashSet(StringComparer.Ordinal);
        Assert.Contains("/api/trucks/{truckId:int}/history", patterns);
        Assert.Contains("/api/trucks/options", patterns);
        Assert.Contains("/api/trucks/lookups/employees", patterns);
        Assert.Contains("/api/trucks/lookups/employees/{employeeId:int}", patterns);
        Assert.Contains(endpoints, e => e.Pattern == "/api/trucks/{truckId:int}" && e.Methods.Contains("PUT"));
    }

    [Fact]
    public void Only_the_maintenance_popup_needs_its_legacy_sub_form_permission()
    {
        var endpoints = Endpoints();

        var maintenance = endpoints.Where(e => e.Pattern.Contains("/maintenance", StringComparison.Ordinal)).ToList();
        Assert.Equal(4, maintenance.Count);
        Assert.All(maintenance, e => Assert.Equal(LegacyMenus.TruckMaintenanceOperation, e.Permissions[0].Operation));
        Assert.All(endpoints.Except(maintenance), e => Assert.Null(e.Permissions[0].Operation));
        Assert.Contains(maintenance, e => e.Pattern == "/api/trucks/{truckId:int}/maintenance/{maintenanceDate:datetime}" && e.Methods.Contains("DELETE"));
        Assert.Contains(maintenance, e => e.Pattern == "/api/trucks/{truckId:int}/maintenance/{maintenanceDate:datetime}" && e.Methods.Contains("PUT"));
    }

    [Fact]
    public async Task A_truck_without_its_required_fields_returns_camel_case_field_errors()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/trucks", new { vin = " ", mileage = (int?)null, activeIndicator = "X" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation.failed", json.GetProperty("code").GetString());
        var errors = json.GetProperty("errors");
        Assert.Equal("Assigned Truck Num is required.", errors.GetProperty("assignedTruckNumber")[0].GetString());
        Assert.Equal("VIN is required.", errors.GetProperty("vin")[0].GetString());
        Assert.Equal("Mileage is required.", errors.GetProperty("mileage")[0].GetString());
        Assert.Equal("Use Y or N.", errors.GetProperty("activeIndicator")[0].GetString());
    }

    [Fact]
    public async Task Writing_a_truck_needs_update()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/trucks", new { vin = "1GCWGAFP2S1264527" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_search_mode_is_rejected()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var response = await factory.CreateClientFor().GetAsync("/api/trucks?searchBy=color&search=red");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Search by employeeId, employeeLastName, truckNumber or vin.", json.GetProperty("errors").GetProperty("searchBy")[0].GetString());
    }

    [Fact]
    public async Task A_maintenance_record_without_a_date_returns_field_errors()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/trucks/5/maintenance", new { maintenanceAmount = 12.345 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Maint Date is required.", errors.GetProperty("maintenanceDate")[0].GetString());
        Assert.Equal("Use at most 6 digits before and 2 after the decimal point.", errors.GetProperty("maintenanceAmount")[0].GetString());
    }

    [Fact]
    public async Task Changing_maintenance_needs_update_on_the_sub_form()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var client = factory.CreateClientFor();

        var post = await client.PostAsJsonAsync("/api/trucks/5/maintenance", new { maintenanceDate = "2026-12-01" });
        var delete = await client.DeleteAsync("/api/trucks/5/maintenance/2026-12-01T15:30:00.997");

        Assert.Equal(HttpStatusCode.Forbidden, post.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Deleting_maintenance_needs_its_row_version()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().DeleteAsync("/api/trucks/5/maintenance/2026-12-01T15:30:00.997");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("record.row_version_required", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }
}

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

/// <summary>
/// Routes, permissions and validation (before any database read) of the Manufacturer, Client Inventory / Receiving
/// Report, Client Site Lookups and Client Shipping Markup screens.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class MaintainScreenEndpointTests(ApiFactory factory)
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
            .Where(e => e.Pattern == prefix || e.Pattern.StartsWith(prefix + "/", StringComparison.Ordinal))
            .ToList();

    [Theory]
    [InlineData("/api/manufacturers", LegacyMenus.Manufacturer, false)]
    [InlineData("/api/automated-reports/client-inventory", LegacyMenus.CcRptClientInventory, true)]
    [InlineData("/api/automated-reports/client-receiving", LegacyMenus.CcRptClientReceiving, true)]
    [InlineData("/api/client-shipping-markup", LegacyMenus.CcShipMethod, false)]
    [InlineData("/api/client-site-lookups", LegacyMenus.ClientSiteInfo, false)]
    [InlineData("/api/employee-phone-numbers", LegacyMenus.EmployeePhone, true)]
    [InlineData("/api/employee-skill-assignment", LegacyMenus.EmployeeSkillAssignment, false)]
    [InlineData("/api/employee-login-activity", LegacyMenus.EmployeeLoginActivity, false)]
    [InlineData("/api/business-data", LegacyMenus.BusinessData, false)]
    public void Every_route_needs_the_legacy_menu_and_only_the_reports_and_phone_numbers_delete(string prefix, string menu, bool deletes)
    {
        var endpoints = Endpoints(prefix);

        Assert.NotEmpty(endpoints);
        Assert.All(endpoints, e => Assert.Equal([menu], e.Menus));
        Assert.Equal(deletes, endpoints.Any(e => e.Methods.Contains("DELETE")));
    }

    [Fact]
    public void The_lookup_routes_of_each_screen_are_mapped()
    {
        var patterns = new[] { "/api/manufacturers", "/api/automated-reports", "/api/client-shipping-markup", "/api/client-site-lookups" }
            .SelectMany(Endpoints)
            .Select(e => e.Pattern)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains("/api/manufacturers/lookups/countries", patterns);
        Assert.Contains("/api/manufacturers/lookups/states", patterns);
        foreach (var lookup in new[] { "options", "clients", "contracts", "serial-attributes", "report-types", "frequencies", "formats" })
        {
            Assert.Contains($"/api/automated-reports/client-inventory/lookups/{lookup}", patterns);
            Assert.Contains($"/api/automated-reports/client-receiving/lookups/{lookup}", patterns);
        }

        Assert.Contains("/api/automated-reports/client-inventory/lookups/shortage-types", patterns);
        Assert.Contains("/api/automated-reports/client-receiving/lookups/subclients", patterns);
        Assert.Contains("/api/client-shipping-markup/{clientId:int}/{shipCd}/{contractCd?}", patterns);
        Assert.Contains("/api/client-shipping-markup/lookups/ship-methods", patterns);
        Assert.Contains("/api/client-site-lookups/clients", patterns);
        Assert.Contains("/api/client-site-lookups/{clientId:int}/{clientUid}", patterns);
    }

    [Fact]
    public async Task The_report_frequencies_are_the_legacy_list()
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            var json = await factory.CreateClientFor().GetFromJsonAsync<JsonElement>("/api/automated-reports/client-inventory/lookups/frequencies");
            Assert.Equal(["D", "W", "E", "M"], json.EnumerateArray().Select(e => e.GetProperty("value").GetString()));
            Assert.Equal("Daily(Tuesday - Saturday)", json[0].GetProperty("label").GetString());
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Fact]
    public async Task An_invalid_manufacturer_returns_camel_case_field_errors_before_any_database_read()
    {
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/manufacturers", new { manufShortName = "TOOLONGNAME", glManufCd = "A" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Manufacturer Long Name is required.", errors.GetProperty("manufName")[0].GetString());
        Assert.Equal("Use at most 8 characters.", errors.GetProperty("manufShortName")[0].GetString());
        Assert.Equal("Enter a two-digit GL manufacturer code.", errors.GetProperty("glManufCd")[0].GetString());
    }

    [Fact]
    public async Task An_invalid_report_and_markup_are_rejected_before_any_database_read()
    {
        var client = factory.CreateClientFor();

        var report = await client.PostAsJsonAsync("/api/automated-reports/client-receiving", new { rptFreq = "DD" });
        Assert.Equal(HttpStatusCode.BadRequest, report.StatusCode);
        var reportErrors = (await report.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Client is required.", reportErrors.GetProperty("clientId")[0].GetString());
        Assert.Equal("Use at most 1 characters.", reportErrors.GetProperty("rptFreq")[0].GetString());

        var markup = await client.PostAsJsonAsync("/api/client-shipping-markup", new { clientId = 19, markupPct = 1234.5 });
        Assert.Equal(HttpStatusCode.BadRequest, markup.StatusCode);
        var markupErrors = (await markup.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(markupErrors.TryGetProperty("shipCd", out _));
        Assert.True(markupErrors.TryGetProperty("markupPct", out _));
    }

    [Theory]
    [InlineData("/api/manufacturers")]
    [InlineData("/api/automated-reports/client-inventory")]
    [InlineData("/api/client-shipping-markup")]
    public async Task Writes_need_update_permission(string url)
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            var response = await factory.CreateClientFor().PostAsJsonAsync(url, new { });
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

            var save = await factory.CreateClientFor().PutAsJsonAsync("/api/client-site-lookups/19/19-ATTS106", new { });
            Assert.Equal(HttpStatusCode.Forbidden, save.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Fact]
    public async Task Manufacturers_and_markups_cannot_be_deleted()
    {
        var client = factory.CreateClientFor();
        var manufacturer = await client.DeleteAsync("/api/manufacturers/5");
        var markup = await client.DeleteAsync("/api/client-shipping-markup/19/UPS");

        Assert.True(manufacturer.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, manufacturer.StatusCode.ToString());
        Assert.True(markup.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, markup.StatusCode.ToString());
    }
}

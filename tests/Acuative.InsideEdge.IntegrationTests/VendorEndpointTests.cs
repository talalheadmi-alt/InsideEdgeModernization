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

/// <summary>Routes, permissions and validation of /api/vendors that need no database.</summary>
[Collection(ApiCollection.Name)]
public sealed class VendorEndpointTests(ApiFactory factory)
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
            .Where(e => e.Pattern.StartsWith("/api/vendors", StringComparison.Ordinal))
            .ToList();

    [Fact]
    public void A_vendor_has_no_delete_and_every_route_needs_the_vendor_menu()
    {
        var endpoints = Endpoints();

        Assert.DoesNotContain(endpoints, e => e.Pattern == "/api/vendors/{vndrId:int}" && e.Methods.Contains("DELETE"));
        Assert.All(endpoints, e => Assert.Equal(LegacyMenus.Vendor, Assert.Single(e.Permissions).Menu));
        var patterns = endpoints.Select(e => e.Pattern).ToHashSet(StringComparer.Ordinal);
        foreach (var lookup in new[] { "vendor-types", "terms", "countries", "states", "by-employee", "employees", "contact-types" })
        {
            Assert.Contains($"/api/vendors/lookups/{lookup}", patterns);
        }
    }

    [Fact]
    public void The_popups_need_their_legacy_sub_form_permissions()
    {
        var endpoints = Endpoints();

        var employees = endpoints.Where(e => e.Pattern.Contains("/employees", StringComparison.Ordinal)).ToList();
        var contacts = endpoints.Where(e => e.Pattern.Contains("/contact", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(employees);
        Assert.NotEmpty(contacts);
        Assert.All(employees, e => Assert.Equal(LegacyMenus.VendorEmployeeOperation, e.Permissions[0].Operation));
        Assert.All(contacts, e => Assert.Equal(LegacyMenus.VendorContactOperation, e.Permissions[0].Operation));
        Assert.Contains(employees, e => e.Pattern == "/api/vendors/{vndrId:int}/employees/{empId:int}" && e.Methods.Contains("DELETE"));
        Assert.Contains(contacts, e => e.Pattern == "/api/vendors/{vndrId:int}/contacts/{contactId:int}" && e.Methods.Contains("PUT"));
    }

    [Fact]
    public async Task A_vendor_without_its_required_fields_returns_camel_case_field_errors()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/vendors", new { vndrName = " ", activeInd = "X" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation.failed", json.GetProperty("code").GetString());
        var errors = json.GetProperty("errors");
        Assert.Equal("Vendor Name is required.", errors.GetProperty("vndrName")[0].GetString());
        Assert.Equal("Vendor Type is required.", errors.GetProperty("vndrTypeCd")[0].GetString());
        Assert.Equal("Terms is required.", errors.GetProperty("termsCd")[0].GetString());
        Assert.Equal("Country is required.", errors.GetProperty("vndrCountry")[0].GetString());
        Assert.Equal("Use Y or N.", errors.GetProperty("activeInd")[0].GetString());
    }

    [Fact]
    public async Task Writing_a_vendor_needs_update()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/vendors", new { vndrName = "ACME" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}

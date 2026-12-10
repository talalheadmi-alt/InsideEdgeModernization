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

/// <summary>Routes, permissions and validation of /api/sites that need no database.</summary>
[Collection(ApiCollection.Name)]
public sealed class SiteEndpointTests(ApiFactory factory)
{
    private sealed record Mapped(string Pattern, IReadOnlyList<string> Methods, IReadOnlyList<(string Menu, string? Operation, string Level)> Permissions);

    private IReadOnlyList<Mapped> Endpoints() =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(e => new Mapped(
                "/" + (e.RoutePattern.RawText ?? string.Empty).Trim('/'),
                e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.ToList() ?? [],
                e.Metadata.GetOrderedMetadata<AuthorizationPolicy>()
                    .SelectMany(p => p.Requirements)
                    .Where(r => r.GetType().Name == "PermissionRequirement")
                    .Select(r => (
                        (string)r.GetType().GetProperty("MenuName")!.GetValue(r)!,
                        (string?)r.GetType().GetProperty("OperationName")!.GetValue(r),
                        r.GetType().GetProperty("MinimumLevel")!.GetValue(r)!.ToString()!))
                    .ToList()))
            .Where(e => e.Pattern.StartsWith("/api/sites", StringComparison.Ordinal))
            .ToList();

    [Fact]
    public void A_site_has_no_delete_and_every_route_needs_the_sites_menu()
    {
        var endpoints = Endpoints();

        Assert.NotEmpty(endpoints);
        Assert.DoesNotContain(endpoints, e => e.Pattern == "/api/sites/{siteId:int}" && e.Methods.Contains("DELETE"));
        Assert.All(endpoints, e =>
        {
            var permission = Assert.Single(e.Permissions);
            Assert.Equal(LegacyMenus.Site, permission.Menu);
            Assert.Null(permission.Operation);
            Assert.Equal(e.Methods.Contains("GET") ? nameof(PermissionLevel.View) : nameof(PermissionLevel.Update), permission.Level);
        });
        var patterns = endpoints.Select(e => e.Pattern).ToHashSet(StringComparer.Ordinal);
        foreach (var lookup in new[] { "countries", "search-countries", "clients", "client-codes", "zip", "contact-types" })
        {
            Assert.Contains($"/api/sites/lookups/{lookup}", patterns);
        }

        Assert.Contains(endpoints, e => e.Pattern == "/api/sites/{siteId:int}/contacts/{contactId:int}" && e.Methods.Contains("DELETE"));
        Assert.Contains(endpoints, e => e.Pattern == "/api/sites/{siteId:int}/comments" && e.Methods.Contains("PUT"));
        Assert.Contains(endpoints, e => e.Pattern == "/api/sites/{siteId:int}/comments" && e.Methods.Contains("DELETE"));
        Assert.Contains(endpoints, e => e.Pattern == "/api/sites/{siteId:int}/history" && e.Methods.Contains("GET"));
        Assert.Contains("/api/sites/options", patterns);
    }

    [Fact]
    public async Task A_site_without_its_required_fields_returns_camel_case_field_errors_with_the_legacy_captions()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/sites", new { siteName = " ", activeInd = "X" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation.failed", json.GetProperty("code").GetString());
        var errors = json.GetProperty("errors");
        Assert.Equal("Site Name is required.", errors.GetProperty("siteName")[0].GetString());
        Assert.Equal("Address 1 is required.", errors.GetProperty("siteAddr1")[0].GetString());
        Assert.Equal("Zip Code is required.", errors.GetProperty("siteZip")[0].GetString());
        Assert.Equal("Country is required.", errors.GetProperty("siteCountry")[0].GetString());
        Assert.Equal("Site Status is required.", errors.GetProperty("statusCd")[0].GetString());
        Assert.Equal("Site Type is required.", errors.GetProperty("siteTypeCd")[0].GetString());
        Assert.Equal("Use Y or N.", errors.GetProperty("activeInd")[0].GetString());
    }

    [Theory]
    [InlineData("?searchBy=everything&search=ab", "searchBy", "Search by Site ID, Assigned Client, Location Code, Site Code, Site Country, Site Name, Site Phone #, Site Zip Code or Store Number.")]
    [InlineData("?searchBy=siteName&search=a", "search", "Enter at least 2 characters to search by Site Name.")]
    [InlineData("?searchBy=siteId&search=abc", "search", "Enter a Site ID between 1 and 2147483647.")]
    [InlineData("?searchBy=storeNumber", "search", "Enter or select the value to search by.")]
    public async Task A_search_keeps_the_legacy_search_rules(string query, string field, string message)
    {
        factory.Permissions.Level = PermissionLevel.View;
        var response = await factory.CreateClientFor().GetAsync("/api/sites" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(message, json.GetProperty("errors").GetProperty(field)[0].GetString());
    }

    [Fact]
    public async Task Writing_a_site_or_a_site_contact_needs_update()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var client = factory.CreateClientFor();

        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/sites", new { siteName = "ACME" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync("/api/sites/5", new { siteName = "ACME" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/sites/5/contacts", new { contactFirstName = "JOHN" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/api/sites/5/contacts/9")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync("/api/sites/5/comments", new { comments = "Gate code" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/api/sites/5/comments")).StatusCode);
    }

    [Fact]
    public async Task Reading_sites_needs_view()
    {
        factory.Permissions.Level = PermissionLevel.None;
        var response = await factory.CreateClientFor().GetAsync("/api/sites?searchBy=siteName&search=AC");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}

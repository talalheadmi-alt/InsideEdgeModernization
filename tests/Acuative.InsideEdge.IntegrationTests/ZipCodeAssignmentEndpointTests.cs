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

/// <summary>Routes, permissions and validation of /api/zip-code-assignment that need no database.</summary>
[Collection(ApiCollection.Name)]
public sealed class ZipCodeAssignmentEndpointTests(ApiFactory factory)
{
    private const string Root = "/api/zip-code-assignment";

    private sealed record Mapped(string Pattern, IReadOnlyList<string> Methods, IReadOnlyList<(string Menu, string? Operation, PermissionLevel Level)> Permissions);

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
                        (PermissionLevel)r.GetType().GetProperty("MinimumLevel")!.GetValue(r)!))
                    .ToList()))
            .Where(e => e.Pattern.StartsWith(Root, StringComparison.Ordinal))
            .ToList();

    [Fact]
    public void Every_route_needs_the_legacy_menu_and_writes_need_update()
    {
        var endpoints = Endpoints();

        Assert.Equal(14, endpoints.Count);
        Assert.DoesNotContain(endpoints, e => e.Methods.Contains("DELETE") || e.Methods.Contains("PUT"));
        Assert.All(endpoints, e => Assert.Equal(LegacyMenus.ZipCodeAssignment, Assert.Single(e.Permissions).Menu));
        Assert.All(
            endpoints.Where(e => e.Methods.Contains("POST") && !e.Pattern.EndsWith("/search", StringComparison.Ordinal)),
            e => Assert.Equal(PermissionLevel.Update, e.Permissions[0].Level));
        Assert.All(endpoints.Where(e => e.Methods.Contains("GET")), e => Assert.Equal(PermissionLevel.View, e.Permissions[0].Level));
        var patterns = endpoints.Select(e => e.Pattern).ToHashSet(StringComparer.Ordinal);
        foreach (var action in new[] { "assign", "reassign", "erase" })
        {
            Assert.Contains($"{Root}/technicians/{{employeeId:int}}/zip-codes/{action}", patterns);
        }
    }

    [Fact]
    public void The_unassigned_zip_popup_needs_its_legacy_sub_form_permission()
    {
        var popup = Endpoints().Where(e => e.Pattern.Contains("/unassigned", StringComparison.Ordinal)).ToList();

        Assert.Equal(2, popup.Count);
        Assert.All(popup, e => Assert.Equal(LegacyMenus.UnassignedZipCodeOperation, e.Permissions[0].Operation));
        Assert.Contains(popup, e => e.Methods.Contains("POST") && e.Permissions[0].Level == PermissionLevel.Update);
        Assert.All(Endpoints().Where(e => !e.Pattern.Contains("/unassigned", StringComparison.Ordinal)), e => Assert.Null(e.Permissions[0].Operation));
    }

    [Fact]
    public async Task A_search_without_a_state_returns_the_legacy_please_select_message()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var response = await factory.CreateClientFor().PostAsJsonAsync($"{Root}/zip-codes/search", new { filter = new { country = "US", option = "state", states = Array.Empty<string>() } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation.failed", json.GetProperty("code").GetString());
        Assert.Equal("Please select State.", json.GetProperty("errors").GetProperty("states")[0].GetString());
    }

    [Fact]
    public async Task A_reversed_usa_zip_code_block_and_an_unknown_country_are_field_errors()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var client = factory.CreateClientFor();

        var reversed = await client.PostAsJsonAsync(
            $"{Root}/technicians/7/zip-codes/erase",
            new { filter = new { country = "US", option = "zipCodeBlock", zipFrom = "75099", zipThru = "75001" } });
        Assert.Equal(HttpStatusCode.BadRequest, reversed.StatusCode);
        var json = await reversed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Zipcode From cannot be greater than Zipcode Thru.", json.GetProperty("errors").GetProperty("zipFrom")[0].GetString());

        var country = await client.GetAsync($"{Root}/lookups/states?country=MX");
        Assert.Equal(HttpStatusCode.BadRequest, country.StatusCode);
        var countryJson = await country.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Country must be USA (US) or Canada (CA).", countryJson.GetProperty("errors").GetProperty("country")[0].GetString());
    }

    [Fact]
    public async Task Assigning_without_ticked_rows_is_rejected_before_any_database_read()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PostAsJsonAsync(
            $"{Root}/technicians/7/zip-codes/assign",
            new { filter = new { country = "US" }, selectAll = false, zipCodes = Array.Empty<object>() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(
            "Select the zip codes to assign: tick Reassign(Y/N) or use Select All.",
            json.GetProperty("errors").GetProperty("zipCodes")[0].GetString());
    }

    [Fact]
    public async Task The_unassigned_filter_is_checked_before_any_database_read()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var response = await factory.CreateClientFor().GetAsync($"{Root}/unassigned?country=US&column=zone&operator=eq&value=north");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Zone must be a whole number.", json.GetProperty("errors").GetProperty("value")[0].GetString());
    }

    [Theory]
    [InlineData("/technicians/7/zip-codes/assign")]
    [InlineData("/technicians/7/zip-codes/reassign")]
    [InlineData("/technicians/7/zip-codes/erase")]
    [InlineData("/unassigned/assign")]
    public async Task Writes_need_update(string path)
    {
        factory.Permissions.Level = PermissionLevel.View;
        var response = await factory.CreateClientFor().PostAsJsonAsync(Root + path, new { });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Reads_need_a_sign_in_and_a_permission()
    {
        var anonymous = await factory.CreateClient().GetAsync($"{Root}/technicians?search=1");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        factory.Permissions.Level = PermissionLevel.None;
        try
        {
            var none = await factory.CreateClientFor().GetAsync($"{Root}/technicians?search=1");
            Assert.Equal(HttpStatusCode.Forbidden, none.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }
}

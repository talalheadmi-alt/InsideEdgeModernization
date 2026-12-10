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

/// <summary>Routes, permissions and validation of /api/labor-codes that need no database.</summary>
[Collection(ApiCollection.Name)]
public sealed class LaborCodeEndpointTests(ApiFactory factory)
{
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
            .Where(e => e.Pattern.StartsWith("/api/labor-codes", StringComparison.Ordinal))
            .ToList();

    private static async Task<JsonElement> Problem(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public void A_labor_code_has_no_delete_and_every_route_needs_the_labor_codes_menu()
    {
        var endpoints = Endpoints();

        Assert.NotEmpty(endpoints);
        Assert.DoesNotContain(endpoints, e => e.Methods.Contains("DELETE"));
        Assert.All(endpoints, e => Assert.Equal(LegacyMenus.LaborCode, Assert.Single(e.Permissions).Menu));
        Assert.All(endpoints.Where(e => e.Methods.Contains("GET")), e => Assert.Equal(PermissionLevel.View, e.Permissions[0].Level));
        Assert.All(endpoints.Where(e => !e.Methods.Contains("GET")), e => Assert.Equal(PermissionLevel.Update, e.Permissions[0].Level));
        var routes = endpoints.SelectMany(e => e.Methods.Select(m => $"{m} {e.Pattern}")).ToHashSet(StringComparer.Ordinal);
        foreach (var route in new[]
        {
            "GET /api/labor-codes", "GET /api/labor-codes/by-code", "POST /api/labor-codes", "PUT /api/labor-codes/by-code",
            "GET /api/labor-codes/options", "GET /api/labor-codes/lookups/labor-types", "GET /api/labor-codes/lookups/labor-classes",
            "GET /api/labor-codes/lookups/tax-codes", "GET /api/labor-codes/rates", "PUT /api/labor-codes/rates", "POST /api/labor-codes/rates/copy",
            "GET /api/labor-codes/rates/lookups/clients", "GET /api/labor-codes/rates/lookups/contracts",
        })
        {
            Assert.Contains(route, routes);
        }
    }

    [Fact]
    public async Task A_labor_code_without_its_required_fields_returns_the_legacy_captions()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/labor-codes", new { laborCd = "T-T&T", laborDesc = " ", activeInd = "X" });

        var json = await Problem(response, HttpStatusCode.BadRequest);
        Assert.Equal("validation.failed", json.GetProperty("code").GetString());
        var errors = json.GetProperty("errors");
        Assert.Equal("A labor code can contain only letters, digits, spaces, hyphens (-), periods (.) and underscores (_).", errors.GetProperty("laborCd")[0].GetString());
        Assert.Equal("Labor Description is required.", errors.GetProperty("laborDesc")[0].GetString());
        Assert.Equal("Tax Code is required.", errors.GetProperty("taxCdType")[0].GetString());
        Assert.Equal("Labor Type Code is required.", errors.GetProperty("laborTypeCd")[0].GetString());
        Assert.Equal("Labor Class Code is required.", errors.GetProperty("laborClassCd")[0].GetString());
        Assert.Equal("Use Y or N.", errors.GetProperty("activeInd")[0].GetString());
    }

    [Fact]
    public async Task Writing_a_labor_code_needs_update()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var client = factory.CreateClientFor();

        var create = await client.PostAsJsonAsync("/api/labor-codes", new { laborCd = "NEW" });
        var update = await client.PutAsJsonAsync("/api/labor-codes/by-code?laborCd=NEW", new { laborDesc = "X" });
        var rates = await client.PutAsJsonAsync("/api/labor-codes/rates", new { clientId = 19, contractCd = "ATTS001", rates = Array.Empty<object>() });

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, rates.StatusCode);
    }

    [Fact]
    public async Task The_search_accepts_the_legacy_modes_and_sortable_fields_only()
    {
        factory.Permissions.Level = PermissionLevel.View;
        var client = factory.CreateClientFor();

        var mode = await Problem(await client.GetAsync("/api/labor-codes?searchBy=site"), HttpStatusCode.BadRequest);
        var sort = await Problem(await client.GetAsync("/api/labor-codes?sortBy=lastUpdateUserName"), HttpStatusCode.BadRequest);
        var size = await Problem(await client.GetAsync("/api/labor-codes?pageSize=501"), HttpStatusCode.BadRequest);

        Assert.Equal("query.invalid_search_mode", mode.GetProperty("code").GetString());
        Assert.Equal("query.invalid_sort", sort.GetProperty("code").GetString());
        Assert.Equal("query.invalid_page", size.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Saving_labor_rates_validates_the_grid_before_the_database()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PutAsJsonAsync("/api/labor-codes/rates", new
        {
            clientId = 19,
            contractCd = "ATTS001",
            rates = new object[] { new { dayId = 9, hourId = 1, straightTimeRate = 10, minimumBillingHours = 1 } },
        });

        var json = await Problem(response, HttpStatusCode.BadRequest);
        Assert.Equal("The day must be 1 (Sunday) to 8 (Holiday).", json.GetProperty("errors").GetProperty("rates")[0].GetString());
    }

    [Fact]
    public async Task Copying_labor_rates_needs_the_source_contract()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/labor-codes/rates/copy", new { clientId = 19, contractCd = "ATTS001" });

        var errors = (await Problem(response, HttpStatusCode.BadRequest)).GetProperty("errors");
        Assert.Equal("Enter the contract to copy the labor rates from.", errors.GetProperty("fromContractCd")[0].GetString());
        Assert.Equal("Enter the client to copy the labor rates from.", errors.GetProperty("fromClientId")[0].GetString());
    }
}

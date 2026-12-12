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
/// Routes, permissions and validation (before any database read) of /api/scrolling-reports, the legacy Scrolling
/// Reports menu: Critical Shipments, Open Staging Tickets, Pending Cabinet Assemblies and Released Product Tickets.
/// Nothing here touches SQL Server.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class ScrollingReportsEndpointTests
{
    private const string Base = "/api/scrolling-reports";

    private readonly ApiFactory factory;

    /// <summary>Other test classes leave the shared fake permission level changed; every test here starts with Update.</summary>
    public ScrollingReportsEndpointTests(ApiFactory factory)
    {
        this.factory = factory;
        factory.Permissions.Level = PermissionLevel.Update;
    }

    private sealed record Mapped(string Pattern, IReadOnlyList<string> Methods, IReadOnlyList<(string Menu, PermissionLevel Level)> Permissions);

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
                        (PermissionLevel)r.GetType().GetProperty("MinimumLevel")!.GetValue(r)!))
                    .ToList()))
            .Where(e => e.Pattern.StartsWith(Base, StringComparison.Ordinal))
            .ToList();

    public static TheoryData<string, string, string, PermissionLevel> Routes => new()
    {
        { "GET", $"{Base}/critical-shipments/options", LegacyMenus.CriticalShipments, PermissionLevel.View },
        { "GET", $"{Base}/critical-shipments", LegacyMenus.CriticalShipments, PermissionLevel.View },
        { "GET", $"{Base}/open-staging-tickets/options", LegacyMenus.OpenStagingTickets, PermissionLevel.View },
        { "GET", $"{Base}/open-staging-tickets", LegacyMenus.OpenStagingTickets, PermissionLevel.View },
        { "GET", $"{Base}/pending-cabinet-assemblies/options", LegacyMenus.PendingCabinetAssemblies, PermissionLevel.View },
        { "GET", $"{Base}/pending-cabinet-assemblies/contracts", LegacyMenus.PendingCabinetAssemblies, PermissionLevel.View },
        { "GET", $"{Base}/pending-cabinet-assemblies", LegacyMenus.PendingCabinetAssemblies, PermissionLevel.View },
        { "GET", $"{Base}/pending-cabinet-assemblies/products/{{ticketNumber:int}}", LegacyMenus.PendingCabinetAssemblies, PermissionLevel.View },
        { "GET", $"{Base}/released-product-tickets/options", LegacyMenus.ReleasedProductTickets, PermissionLevel.View },
        { "GET", $"{Base}/released-product-tickets", LegacyMenus.ReleasedProductTickets, PermissionLevel.View },
        { "GET", $"{Base}/released-product-tickets/after-5pm", LegacyMenus.ReleasedProductTickets, PermissionLevel.View },
        { "POST", $"{Base}/released-product-tickets/picking-tickets", LegacyMenus.ReleasedProductTickets, PermissionLevel.Update },
        { "GET", $"{Base}/released-product-tickets/picking-tickets/{{ticketNumber:int}}", LegacyMenus.ReleasedProductTickets, PermissionLevel.Update },
    };

    [Theory]
    [MemberData(nameof(Routes))]
    public void Each_route_is_mapped_with_its_legacy_menu_and_level(string method, string pattern, string menu, PermissionLevel level)
    {
        var endpoint = Assert.Single(Endpoints(), e => e.Pattern == pattern && e.Methods.Contains(method));

        Assert.Equal((menu, level), Assert.Single(endpoint.Permissions));
    }

    [Fact]
    public void The_menu_has_no_other_route_and_nothing_deletes()
    {
        var endpoints = Endpoints();

        Assert.Equal(Routes.Count, endpoints.Sum(e => e.Methods.Count));
        Assert.DoesNotContain(endpoints, e => e.Methods.Contains("DELETE") || e.Methods.Contains("PUT"));
    }

    [Theory]
    [InlineData("GET", "/api/scrolling-reports/critical-shipments")]
    [InlineData("GET", "/api/scrolling-reports/critical-shipments?warehouseId=0")]
    [InlineData("GET", "/api/scrolling-reports/open-staging-tickets")]
    [InlineData("GET", "/api/scrolling-reports/pending-cabinet-assemblies?clientId=5&contractCode=C1")]
    [InlineData("GET", "/api/scrolling-reports/released-product-tickets")]
    [InlineData("GET", "/api/scrolling-reports/released-product-tickets/after-5pm")]
    [InlineData("GET", "/api/scrolling-reports/released-product-tickets/picking-tickets/7001")]
    [InlineData("POST", "/api/scrolling-reports/released-product-tickets/picking-tickets")]
    public async Task Every_retrieve_and_print_needs_a_warehouse(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST")
        {
            request.Content = JsonContent.Create(new { warehouseId = (int?)null });
        }

        var response = await factory.CreateClientFor().SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Please select Warehouse.", errors.GetProperty("warehouseId")[0].GetString());
    }

    [Theory]
    [InlineData("/api/scrolling-reports/pending-cabinet-assemblies/contracts")]
    [InlineData("/api/scrolling-reports/pending-cabinet-assemblies/contracts?clientId=0")]
    public async Task Cabinet_contracts_of_no_client_are_empty_without_a_database_read(string url)
    {
        var contracts = await factory.CreateClientFor().GetFromJsonAsync<JsonElement>(url);

        Assert.Equal(0, contracts.GetArrayLength());
    }

    [Theory]
    [InlineData("POST", "/api/scrolling-reports/released-product-tickets/picking-tickets")]
    [InlineData("GET", "/api/scrolling-reports/released-product-tickets/picking-tickets/7001?warehouseId=6668")]
    public async Task Picking_tickets_need_update_permission(string method, string url)
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(new { warehouseId = 6668 }) };

            var response = await factory.CreateClientFor().SendAsync(request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Theory]
    [InlineData("/api/scrolling-reports/critical-shipments/options")]
    [InlineData("/api/scrolling-reports/critical-shipments?warehouseId=6668")]
    [InlineData("/api/scrolling-reports/open-staging-tickets?warehouseId=6668")]
    [InlineData("/api/scrolling-reports/pending-cabinet-assemblies?warehouseId=6668")]
    [InlineData("/api/scrolling-reports/pending-cabinet-assemblies/products/7001")]
    [InlineData("/api/scrolling-reports/released-product-tickets?warehouseId=6668")]
    [InlineData("/api/scrolling-reports/released-product-tickets/after-5pm?warehouseId=6668")]
    public async Task Reads_need_a_sign_in_and_a_permission(string url)
    {
        var anonymous = await factory.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        factory.Permissions.Level = PermissionLevel.None;
        try
        {
            var denied = await factory.CreateClientFor().GetAsync(url);
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }
}

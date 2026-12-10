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

/// <summary>Routes, permissions and validation of /api/products that need no database.</summary>
[Collection(ApiCollection.Name)]
public sealed class ProductEndpointTests(ApiFactory factory)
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
            .Where(e => e.Pattern == "/api/products" || e.Pattern.StartsWith("/api/products/", StringComparison.Ordinal))
            .ToList();

    private static async Task<JsonElement> ErrorsOf(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("errors");
    }

    [Fact]
    public void Every_route_needs_the_product_menu_and_the_popups_their_sub_form_permissions()
    {
        var endpoints = Endpoints();

        Assert.NotEmpty(endpoints);
        Assert.All(endpoints, e => Assert.Equal(LegacyMenus.Product, Assert.Single(e.Permissions).Menu));
        var components = endpoints.Where(e => e.Pattern.Contains("component", StringComparison.Ordinal)).ToList();
        var comments = endpoints.Where(e => e.Pattern.Contains("/comments", StringComparison.Ordinal) || e.Pattern.EndsWith("/memo-codes", StringComparison.Ordinal)).ToList();
        Assert.Equal(3, components.Count);
        Assert.Equal(4, comments.Count);
        Assert.All(components, e => Assert.Equal(LegacyMenus.ProductComponentsOperation, e.Permissions[0].Operation));
        Assert.All(comments, e => Assert.Equal(LegacyMenus.ProductInternalCommentsOperation, e.Permissions[0].Operation));
        Assert.All(endpoints.Except(components).Except(comments), e => Assert.Null(e.Permissions[0].Operation));
    }

    [Fact]
    public void The_screen_routes_and_lookups_are_mapped()
    {
        var routes = Endpoints().SelectMany(e => e.Methods.Select(m => $"{m} {e.Pattern}")).ToHashSet(StringComparer.Ordinal);

        foreach (var route in new[]
        {
            "GET /api/products", "POST /api/products", "GET /api/products/{productKey:int}", "PUT /api/products/{productKey:int}",
            "DELETE /api/products/{productKey:int}", "GET /api/products/{productKey:int}/history", "GET /api/products/options",
            "GET /api/products/{productKey:int}/components", "PUT /api/products/{productKey:int}/components",
            "GET /api/products/{productKey:int}/comments", "POST /api/products/{productKey:int}/comments",
            "DELETE /api/products/{productKey:int}/comments/{commentKey}",
        })
        {
            Assert.Contains(route, routes);
        }

        foreach (var lookup in new[] { "manufacturers", "product-classes", "stocking-codes", "inventory-types", "tax-codes", "component-parts", "memo-codes" })
        {
            Assert.Contains($"GET /api/products/lookups/{lookup}", routes);
        }
    }

    [Fact]
    public async Task A_new_product_without_its_required_fields_returns_the_legacy_captions()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var response = await factory.CreateClientFor().PostAsJsonAsync("/api/products", new { productId = "a", productDesc = " ", activeInd = "X" });

        var errors = await ErrorsOf(response);
        Assert.Equal("Product ID must have at least 2 characters.", errors.GetProperty("productId")[0].GetString());
        Assert.Equal("Manufacturer is required.", errors.GetProperty("manufId")[0].GetString());
        Assert.Equal("Product Desc is required.", errors.GetProperty("productDesc")[0].GetString());
        Assert.Equal("Manufacturer List Price is required.", errors.GetProperty("mfgListPrice")[0].GetString());
        Assert.Equal("Stocking Code is required.", errors.GetProperty("stockingCd")[0].GetString());
        Assert.Equal("Inventory Tracking is required.", errors.GetProperty("prodInvTypeCd")[0].GetString());
        Assert.Equal("Tax Code is required.", errors.GetProperty("taxCdType")[0].GetString());
        Assert.Equal("Use Y or N.", errors.GetProperty("activeInd")[0].GetString());
        Assert.False(errors.TryGetProperty("maintTaxCdType", out _));
    }

    [Theory]
    [InlineData("/api/products?searchBy=productId&search=A", "Enter at least 2 characters of the Product ID.")]
    [InlineData("/api/products?searchBy=productDesc&search=AB", "Enter at least 3 characters of the Product Desc.")]
    [InlineData("/api/products?searchBy=containedPhrase&search=ABCDEFGHIJK", "Enter at most 10 characters of the contained phrase.")]
    public async Task The_legacy_search_lengths_are_checked_before_any_database_read(string url, string message)
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            var errors = await ErrorsOf(await factory.CreateClientFor().GetAsync(url));

            Assert.Equal(message, errors.GetProperty("search")[0].GetString());
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Fact]
    public async Task Writes_need_update_and_the_popups_their_sub_form_permission()
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            var client = factory.CreateClientFor();

            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/products", new { productId = "AB" })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync("/api/products/5/components", new { parts = Array.Empty<object>() })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/products/5/comments", new { commentTypeCd = "PROD-PCK" })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/api/products/5")).StatusCode);

            factory.Permissions.Level = PermissionLevel.None;
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/products/options")).StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Fact]
    public async Task Delete_and_comments_are_checked_before_any_database_read()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var client = factory.CreateClientFor();

        var delete = await client.DeleteAsync("/api/products/5");
        Assert.Equal(HttpStatusCode.BadRequest, delete.StatusCode);
        Assert.Equal("record.row_version_required", (await delete.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        var comment = await ErrorsOf(await client.PostAsJsonAsync("/api/products/5/comments", new { comments = "<>" }));
        Assert.Equal("Select a memo code.", comment.GetProperty("commentTypeCd")[0].GetString());
        Assert.Equal("Enter a comment.", comment.GetProperty("comments")[0].GetString());

        var parts = await ErrorsOf(await client.GetAsync("/api/products/lookups/component-parts?productId=A"));
        Assert.Equal("Enter at least 2 characters of the Product ID.", parts.GetProperty("productId")[0].GetString());
    }
}

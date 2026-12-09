using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acuative.InsideEdge.Application.Identity.Menus;
using Acuative.InsideEdge.Application.Identity.Models;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Acuative.InsideEdge.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class MenuEndpointTests(ApiFactory factory)
{
    private sealed class FakeMenus : IMenuRepository
    {
        public Task<IReadOnlyList<MenuEntry>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<MenuEntry>>(
            [
                new MenuEntry(1, null, "Setup", "Setup", true, true),
                new MenuEntry(2, 1, "Country Codes", "Country Codes", true, true),
                new MenuEntry(3, 1, "Order Entry", "Order Entry", true, true)
            ]);
    }

    private WebApplicationFactory<Program> WithMenus() =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMenuRepository>();
            services.AddSingleton<IMenuRepository, FakeMenus>();
        }));

    [Fact]
    public async Task Requires_a_token()
    {
        var response = await factory.CreateClient().GetAsync("/api/me/menu");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Restricted_password_change_token_is_forbidden()
    {
        var response = await factory.CreateClientFor(passwordChangeRequired: true).GetAsync("/api/me/menu");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Returns_the_tree_with_setup_routes()
    {
        factory.Permissions.Permissions = new UserPermissions(
            [
                new MenuPermission(2, 1, "Country Codes", "Country Codes", PermissionLevel.Update),
                new MenuPermission(3, 1, "Order Entry", "Order Entry", PermissionLevel.View)
            ],
            []);

        using var app = WithMenus();
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", factory.CreateAccessToken());

        var json = await client.GetFromJsonAsync<JsonElement>("/api/me/menu");

        var setup = json.GetProperty("items")[0];
        Assert.Equal("Setup", setup.GetProperty("displayName").GetString());
        Assert.Equal("None", setup.GetProperty("level").GetString());
        var children = setup.GetProperty("children");
        Assert.Equal("countries", children[0].GetProperty("setupRoute").GetString());
        Assert.Equal(JsonValueKind.Null, children[1].GetProperty("setupRoute").ValueKind);
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class SetupMetadataEndpointTests(ApiFactory factory)
{
    [Fact]
    public async Task Requires_a_token()
    {
        var response = await factory.CreateClient().GetAsync("/api/setup/tables/countries");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Restricted_password_change_token_is_forbidden()
    {
        var response = await factory.CreateClientFor(passwordChangeRequired: true).GetAsync("/api/setup/tables/countries");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Returns_the_schema_with_camel_case_names_and_actions()
    {
        factory.Permissions.Level = PermissionLevel.Update;
        var json = await factory.CreateClientFor().GetFromJsonAsync<JsonElement>("/api/setup/tables/automated-reports/code-off");

        Assert.Equal("automated-reports/code-off", json.GetProperty("route").GetString());
        Assert.Equal("Update", json.GetProperty("permission").GetString());
        Assert.Equal("Hard", json.GetProperty("deleteMode").GetString());
        Assert.True(json.GetProperty("canDelete").GetBoolean());
        var first = json.GetProperty("fields")[0];
        Assert.Equal("recordId", first.GetProperty("name").GetString());
        Assert.Equal("integer", first.GetProperty("type").GetString());
        Assert.True(first.GetProperty("isGenerated").GetBoolean());
    }

    [Fact]
    public async Task Unknown_table_is_not_found()
    {
        var response = await factory.CreateClientFor().GetAsync("/api/setup/tables/no-such-table");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Lookups_require_a_token_and_only_serve_lookup_tables()
    {
        var anonymous = await factory.CreateClient().GetAsync("/api/setup/lookups/countries");
        var notALookup = await factory.CreateClientFor().GetAsync("/api/setup/lookups/offices");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, notALookup.StatusCode);
    }
}

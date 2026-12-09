using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>
/// Setup requests are checked by the generated validators before any database call, and the 400 carries the messages of
/// ErrorMessages.resx per field (camelCase), the shape the portal's setup dialog reads.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class SetupValidationEndpointTests(ApiFactory factory)
{
    [Fact]
    public async Task Missing_required_fields_return_400_with_a_message_per_field()
    {
        var problem = await SendAsync(HttpMethod.Post, "/api/carriers", new { });

        Assert.Equal("validation.failed", problem.GetProperty("code").GetString());
        Assert.Equal("One or more fields are invalid.", problem.GetProperty("detail").GetString());
        var errors = problem.GetProperty("errors");
        Assert.Equal(["carrierCountry", "carrierName"], FieldNames(errors));
        Assert.Equal(["Carrier Name is required."], Messages(errors, "carrierName"));
        Assert.Equal(["Carrier Country is required."], Messages(errors, "carrierCountry"));
    }

    [Fact]
    public async Task Text_longer_than_the_column_returns_the_length_message()
    {
        var problem = await SendAsync(HttpMethod.Post, "/api/carriers", new { carrierName = new string('A', 31), carrierCountry = "USA" });

        var errors = problem.GetProperty("errors");
        Assert.Equal(["carrierName"], FieldNames(errors));
        Assert.Equal(["Use at most 30 characters."], Messages(errors, "carrierName"));
    }

    [Fact]
    public async Task An_update_without_its_row_version_is_rejected()
    {
        var problem = await SendAsync(HttpMethod.Put, "/api/carriers/1", new { carrierName = "Acme", carrierCountry = "USA" });

        var errors = problem.GetProperty("errors");
        Assert.Equal(["rowVersion"], FieldNames(errors));
        Assert.Equal(["Row Version is required."], Messages(errors, "rowVersion"));
    }

    private async Task<JsonElement> SendAsync(HttpMethod method, string url, object body)
    {
        factory.Permissions.Level = PermissionLevel.Update;
        using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };

        var response = await factory.CreateClientFor().SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string[] FieldNames(JsonElement errors) =>
        errors.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal).ToArray();

    private static string[] Messages(JsonElement errors, string field) =>
        errors.GetProperty(field).EnumerateArray().Select(message => message.GetString() ?? string.Empty).ToArray();
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>
/// Preservation checks for the backend naming cleanup, for vendor types (/api/vendor-types) and warehouse bins
/// (/api/warehouse-bins): status codes, validation messages and permission checks that are decided before any
/// database call. Request and response field names are written as JSON strings so a rename only touches these literals.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class SetupEndpointBehaviorTests(ApiFactory factory)
{
    private const string BinKey = "/api/warehouse-bins/1/A/3/B";

    [Fact]
    public async Task Vendor_type_create_without_fields_returns_400_with_a_message_per_field()
    {
        var problem = await SendBadRequestAsync(HttpMethod.Post, "/api/vendor-types", new { });

        Assert.Equal("validation.failed", problem.GetProperty("code").GetString());
        var errors = problem.GetProperty("errors");
        Assert.Equal(["vndrTypeCd", "vndrTypeDesc"], FieldNames(errors));
        // Captions are the expanded legacy names, so they must stay the same after the C# properties are renamed.
        Assert.Equal(["Vendor Type Code is required."], Messages(errors, "vndrTypeCd"));
        Assert.Equal(["Vendor Type Description is required."], Messages(errors, "vndrTypeDesc"));
    }

    [Fact]
    public async Task Vendor_type_create_with_too_long_text_and_bad_flag_returns_the_validator_messages()
    {
        var problem = await SendBadRequestAsync(
            HttpMethod.Post, "/api/vendor-types", new { vndrTypeCd = "ABC", vndrTypeDesc = new string('A', 21), activeInd = "X" });

        var errors = problem.GetProperty("errors");
        Assert.Equal(["activeInd", "vndrTypeCd", "vndrTypeDesc"], FieldNames(errors));
        Assert.Equal(["Use at most 2 characters."], Messages(errors, "vndrTypeCd"));
        Assert.Equal(["Use at most 20 characters."], Messages(errors, "vndrTypeDesc"));
        Assert.Equal(["Use Y or N."], Messages(errors, "activeInd"));
    }

    [Fact]
    public async Task Vendor_type_update_without_a_row_version_is_rejected()
    {
        var problem = await SendBadRequestAsync(HttpMethod.Put, "/api/vendor-types/VT", new { vndrTypeDesc = "Parts" });

        var errors = problem.GetProperty("errors");
        Assert.Equal(["rowVersion"], FieldNames(errors));
        Assert.Equal(["Row Version is required."], Messages(errors, "rowVersion"));
    }

    [Fact]
    public async Task Warehouse_bin_create_without_fields_returns_400_with_a_message_per_field()
    {
        var problem = await SendBadRequestAsync(HttpMethod.Post, "/api/warehouse-bins", new { });

        var errors = problem.GetProperty("errors");
        Assert.Equal(["rack", "shelf", "upright", "whseId"], FieldNames(errors));
        Assert.Equal(["Rack is required."], Messages(errors, "rack"));
        Assert.Equal(["Shelf is required."], Messages(errors, "shelf"));
        Assert.Equal(["Upright is required."], Messages(errors, "upright"));
        Assert.Equal(["Warehouse ID is required."], Messages(errors, "whseId"));
    }

    [Fact]
    public async Task Warehouse_bin_update_without_a_row_version_is_rejected()
    {
        var problem = await SendBadRequestAsync(HttpMethod.Put, BinKey, new { comments = "x" });

        var errors = problem.GetProperty("errors");
        Assert.Equal(["rowVersion"], FieldNames(errors));
        Assert.Equal(["Row Version is required."], Messages(errors, "rowVersion"));
    }

    [Theory]
    [InlineData("POST", "/api/vendor-types")]
    [InlineData("PUT", "/api/vendor-types/VT")]
    [InlineData("DELETE", "/api/vendor-types/VT")]
    [InlineData("POST", "/api/warehouse-bins")]
    [InlineData("PUT", BinKey)]
    public async Task Writes_need_update_permission(string method, string url)
    {
        factory.Permissions.Level = PermissionLevel.View;
        try
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), url);
            if (method != "DELETE")
            {
                request.Content = JsonContent.Create(new { });
            }

            var response = await factory.CreateClientFor().SendAsync(request);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Theory]
    [InlineData("/api/vendor-types")]
    [InlineData("/api/vendor-types/VT")]
    [InlineData("/api/warehouse-bins")]
    [InlineData(BinKey)]
    [InlineData("/api/warehouse-bins/lookups/racks")]
    public async Task Reads_need_view_permission(string url)
    {
        factory.Permissions.Level = PermissionLevel.None;
        try
        {
            var response = await factory.CreateClientFor().GetAsync(url);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        finally
        {
            factory.Permissions.Level = PermissionLevel.Update;
        }
    }

    [Theory]
    [InlineData("GET", "/api/vendor-types")]
    [InlineData("POST", "/api/vendor-types")]
    [InlineData("GET", "/api/warehouse-bins")]
    [InlineData("POST", "/api/warehouse-bins")]
    public async Task Anonymous_calls_return_401(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST")
        {
            request.Content = JsonContent.Create(new { });
        }

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<JsonElement> SendBadRequestAsync(HttpMethod method, string url, object body)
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

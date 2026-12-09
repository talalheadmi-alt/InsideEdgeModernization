using System.Net;
using System.Net.Http.Json;

namespace Acuative.InsideEdge.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class ProfileEndpointTests(ApiFactory factory)
{
    [Theory]
    [InlineData("/api/me/profile")]
    public async Task Profile_requires_a_token(string url)
    {
        var response = await factory.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Profile_is_forbidden_for_a_restricted_token()
    {
        var client = factory.CreateClientFor(passwordChangeRequired: true);

        var get = await client.GetAsync("/api/me/profile");
        var put = await client.PutAsJsonAsync("/api/me/profile", new { phones = Array.Empty<object>() });

        Assert.Equal(HttpStatusCode.Forbidden, get.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
    }

    [Fact]
    public async Task Logout_all_requires_a_full_token()
    {
        var anonymous = await factory.CreateClient().PostAsync("/api/auth/logout-all", null);
        var restricted = await factory.CreateClientFor(passwordChangeRequired: true).PostAsync("/api/auth/logout-all", null);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, restricted.StatusCode);
    }
}

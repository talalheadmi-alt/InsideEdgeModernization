using System.Net;
using System.Text.Json;

namespace Acuative.InsideEdge.IntegrationTests;

/// <summary>The API host serves the Angular portal from wwwroot (a temporary folder in these tests).</summary>
[Collection(ApiCollection.Name)]
public sealed class PortalHostingTests(ApiFactory factory)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/setup/countries")]
    [InlineData("/profile?changePassword=1")]
    public async Task Portal_pages_return_index_html_without_caching(string url)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(url, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<app-root></app-root>", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.True(response.Headers.CacheControl?.NoCache);
    }

    [Fact]
    public async Task Hashed_bundles_are_cached_for_a_year()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/" + ApiFactory.PortalBundle, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cacheControl = response.Headers.CacheControl;
        Assert.NotNull(cacheControl);
        Assert.True(cacheControl.Public);
        Assert.Equal(TimeSpan.FromDays(365), cacheControl.MaxAge);
        Assert.Contains(cacheControl.Extensions, extension => extension.Name == "immutable");
    }

    [Fact]
    public async Task Missing_files_return_404_instead_of_the_portal()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/chunk-MISSING1.js", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_api_routes_return_a_problem_instead_of_the_portal()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/no-such-endpoint/42", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("api.not_found", body.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Known_api_routes_still_require_a_token()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/me/profile", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/setup/countries")]
    [InlineData("/api/no-such-endpoint")]
    public async Task Responses_carry_the_security_headers(string url)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(url, UriKind.Relative));

        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("DENY", Header(response, "X-Frame-Options"));
        Assert.Equal("strict-origin-when-cross-origin", Header(response, "Referrer-Policy"));
        var csp = Header(response, "Content-Security-Policy");
        Assert.Contains("default-src 'self'", csp, StringComparison.Ordinal);
        Assert.Contains("script-src 'self';", csp, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", csp, StringComparison.Ordinal);
    }

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : string.Empty;
}

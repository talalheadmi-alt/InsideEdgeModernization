using System.Net.Http.Headers;
using System.Text;
using Acuative.InsideEdge.Integrations.Common;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.Ups;

/// <summary>The UPS OAuth token (POST /security/v1/oauth/token, client credentials as Basic authentication).</summary>
public sealed class UpsTokenProvider(IOptions<UpsOptions> options, TimeProvider timeProvider) : OAuthTokenProvider(timeProvider)
{
    protected override string Name => "UPS";

    protected override HttpRequestMessage CreateTokenRequest()
    {
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{options.Value.ClientId}:{options.Value.ClientSecret}"));
        var request = new HttpRequestMessage(HttpMethod.Post, "security/v1/oauth/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        return request;
    }
}

using Acuative.InsideEdge.Integrations.Common;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.FedEx;

/// <summary>The FedEx OAuth token (POST /oauth/token, client credentials in the form body).</summary>
public sealed class FedExTokenProvider(IOptions<FedExOptions> options, TimeProvider timeProvider) : OAuthTokenProvider(timeProvider)
{
    protected override string Name => "FedEx";

    protected override HttpRequestMessage CreateTokenRequest() =>
        new(HttpMethod.Post, "oauth/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = options.Value.ClientId,
                ["client_secret"] = options.Value.ClientSecret,
            }),
        };
}

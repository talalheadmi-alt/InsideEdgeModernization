using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Acuative.InsideEdge.PerformanceTests;

/// <summary>
/// An access token like the API's JwtTokenService issues (HS256, issuer and audience "InsideEdge"), signed with the key
/// the runner gave the API for this run. Logging in per virtual user would only measure the login rate limit.
/// </summary>
internal static class TestToken
{
    public static string Create(string signingKey, int employeeId, TimeSpan lifetime)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var header = Encode(JsonSerializer.SerializeToUtf8Bytes(new { alg = "HS256", typ = "JWT" }));
        var payload = Encode(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
        {
            ["sub"] = employeeId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["name"] = "Load test",
            ["jti"] = Guid.NewGuid().ToString("N"),
            ["ie_auth_mode"] = "InsidEdge",
            ["iss"] = "InsideEdge",
            ["aud"] = "InsideEdge",
            ["iat"] = now,
            ["nbf"] = now,
            ["exp"] = now + (long)lifetime.TotalSeconds,
        }));

        var signature = Encode(HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingKey), Encoding.ASCII.GetBytes($"{header}.{payload}")));
        return $"{header}.{payload}.{signature}";
    }

    private static string Encode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

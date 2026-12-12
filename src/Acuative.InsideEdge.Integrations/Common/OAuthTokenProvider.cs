using System.Globalization;
using System.Text.Json;

namespace Acuative.InsideEdge.Integrations.Common;

/// <summary>
/// An OAuth 2.0 client-credentials token of one carrier, cached until a minute before it expires. Registered as a
/// singleton so every typed client shares it; one request refreshes it at a time.
/// </summary>
public abstract class OAuthTokenProvider(TimeProvider timeProvider) : IDisposable
{
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(1);
    private readonly SemaphoreSlim _refresh = new(1, 1);
    private string? _token;
    private DateTimeOffset _expiresAt;

    public async Task<string> GetAsync(HttpClient http, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(http);
        if (Current() is { } cached)
        {
            return cached;
        }

        await _refresh.WaitAsync(ct);
        try
        {
            if (Current() is { } refreshed)
            {
                return refreshed;
            }

            using var request = CreateTokenRequest();
            using var response = await http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"{Name} rejected the client credentials ({(int)response.StatusCode}).", null, response.StatusCode);
            }

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var root = document.RootElement;
            var token = root.TryGetProperty("access_token", out var value) ? value.GetString() : null;
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new HttpRequestException($"{Name} returned no access token.");
            }

            _token = token;
            _expiresAt = timeProvider.GetUtcNow().AddSeconds(ExpiresInSeconds(root));
            return token;
        }
        finally
        {
            _refresh.Release();
        }
    }

    /// <summary>Forgets the token after the carrier refused it (401), so the next call fetches a new one.</summary>
    public void Invalidate(string token)
    {
        if (string.Equals(_token, token, StringComparison.Ordinal))
        {
            _token = null;
        }
    }

    public void Dispose()
    {
        _refresh.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>The carrier name used in messages.</summary>
    protected abstract string Name { get; }

    /// <summary>The token request (relative to the client's base address).</summary>
    protected abstract HttpRequestMessage CreateTokenRequest();

    private string? Current() => _token is { } token && timeProvider.GetUtcNow() < _expiresAt - RefreshMargin ? token : null;

    /// <summary>expires_in is a number (FedEx) or a string (UPS); one hour when missing.</summary>
    private static double ExpiresInSeconds(JsonElement root)
    {
        if (!root.TryGetProperty("expires_in", out var value))
        {
            return 3600;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetDouble(out var seconds) => seconds,
            JsonValueKind.String when double.TryParse(value.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var seconds) => seconds,
            _ => 3600,
        };
    }
}

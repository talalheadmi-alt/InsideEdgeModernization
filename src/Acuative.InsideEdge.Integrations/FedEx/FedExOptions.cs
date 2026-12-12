namespace Acuative.InsideEdge.Integrations.FedEx;

/// <summary>
/// FedEx Track API (REST, OAuth client credentials; it replaced the SOAP Track Web Service the legacy TrackService used).
/// ClientId and ClientSecret come from user-secrets or the vault, never from appsettings.
/// </summary>
public sealed class FedExOptions
{
    public const string SectionName = "Integrations:FedEx";

    public bool Enabled { get; set; }

    /// <summary>https://apis.fedex.com (production) or https://apis-sandbox.fedex.com.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty; // keep in user-secrets / vault

    public string AccountNumber { get; set; } = string.Empty;

    /// <summary>Every scan, not only the latest (legacy IncludeDetailTracking = YES).</summary>
    public bool IncludeDetailedScans { get; set; } = true;

    public string Locale { get; set; } = "en_US";

    public int TimeoutSeconds { get; set; } = 30;

    public bool IsConfigured =>
        Enabled && Uri.IsWellFormedUriString(BaseUrl, UriKind.Absolute)
        && !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}

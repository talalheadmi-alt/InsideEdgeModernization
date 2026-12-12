namespace Acuative.InsideEdge.Integrations.Ups;

/// <summary>
/// UPS Tracking API (REST, OAuth client credentials; it replaced the access-key XML/SOAP Track service the legacy
/// TrackService used). ClientId and ClientSecret come from user-secrets or the vault, never from appsettings.
/// </summary>
public sealed class UpsOptions
{
    public const string SectionName = "Integrations:Ups";

    public bool Enabled { get; set; }

    /// <summary>https://onlinetools.ups.com (production) or https://wwwcie.ups.com (test).</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty; // keep in user-secrets / vault

    /// <summary>The transactionSrc header UPS logs requests under.</summary>
    public string TransactionSource { get; set; } = "InsideEdge";

    public string Locale { get; set; } = "en_US";

    public int TimeoutSeconds { get; set; } = 30;

    public bool IsConfigured =>
        Enabled && Uri.IsWellFormedUriString(BaseUrl, UriKind.Absolute)
        && !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}

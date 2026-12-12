namespace Acuative.InsideEdge.Integrations.Avalara;

public sealed class AvalaraOptions
{
    public const string SectionName = "Integrations:Avalara";

    public bool Enabled { get; set; }

    /// <summary>https://rest.avatax.com (production) or https://sandbox-rest.avatax.com.</summary>
    public string BaseUrl { get; set; } = string.Empty;
    public string AccountId { get; set; } = string.Empty;
    public string LicenseKey { get; set; } = string.Empty; // keep in user-secrets / vault
    public string CompanyCode { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 100;

    public bool IsConfigured =>
        Enabled
        && Uri.TryCreate(BaseUrl?.Trim(), UriKind.Absolute, out _)
        && !string.IsNullOrWhiteSpace(AccountId)
        && !string.IsNullOrWhiteSpace(LicenseKey)
        && !string.IsNullOrWhiteSpace(CompanyCode);
}

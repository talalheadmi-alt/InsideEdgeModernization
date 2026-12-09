namespace Acuative.InsideEdge.Integrations.Avalara;

public sealed class AvalaraOptions
{
    public const string SectionName = "Integrations:Avalara";

    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = string.Empty;
    public string AccountId { get; set; } = string.Empty;
    public string LicenseKey { get; set; } = string.Empty; // keep in user-secrets / vault
    public string CompanyCode { get; set; } = string.Empty;
}

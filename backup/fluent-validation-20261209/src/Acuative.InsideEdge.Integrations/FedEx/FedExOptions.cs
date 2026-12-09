namespace Acuative.InsideEdge.Integrations.FedEx;

public sealed class FedExOptions
{
    public const string SectionName = "Integrations:FedEx";

    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty; // keep in user-secrets / vault
    public string AccountNumber { get; set; } = string.Empty;
}

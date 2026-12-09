namespace Acuative.InsideEdge.Integrations.EzTax;

public sealed class EzTaxOptions
{
    public const string SectionName = "Integrations:EzTax";

    public bool Enabled { get; set; }
    public string EndpointUrl { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty; // keep in user-secrets / vault
}

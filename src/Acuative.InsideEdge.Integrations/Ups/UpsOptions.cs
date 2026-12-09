namespace Acuative.InsideEdge.Integrations.Ups;

public sealed class UpsOptions
{
    public const string SectionName = "Integrations:Ups";

    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty; // keep in user-secrets / vault
}

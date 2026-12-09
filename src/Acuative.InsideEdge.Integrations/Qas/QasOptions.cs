namespace Acuative.InsideEdge.Integrations.Qas;

public sealed class QasOptions
{
    public const string SectionName = "Integrations:Qas";

    public bool Enabled { get; set; }
    public string EndpointUrl { get; set; } = string.Empty;
    public string Layout { get; set; } = string.Empty;
    public string DefaultCountry { get; set; } = "USA";
}

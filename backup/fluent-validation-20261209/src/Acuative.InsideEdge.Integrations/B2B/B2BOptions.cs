namespace Acuative.InsideEdge.Integrations.B2B;

public sealed class B2BOptions
{
    public const string SectionName = "Integrations:B2B";

    public string ConnectionStringName { get; set; } = "DefaultConnection";
    public int CommandTimeoutSeconds { get; set; } = 120;
}

namespace Acuative.InsideEdge.Domain.Setup.Administration;

public sealed class AppVersion : SetupEntity
{
    public string VersionNum { get; set; } = string.Empty;
    public DateTime VersionDt { get; set; }
    public string? Comments { get; set; }
}

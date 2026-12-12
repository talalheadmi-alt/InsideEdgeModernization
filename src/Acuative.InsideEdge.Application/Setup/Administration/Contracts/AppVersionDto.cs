namespace Acuative.InsideEdge.Application.Setup.Administration.Contracts;

public sealed class AppVersionDto
{
    public string VersionNum { get; set; } = string.Empty;
    public DateTime VersionDt { get; set; }
    public string? Comments { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

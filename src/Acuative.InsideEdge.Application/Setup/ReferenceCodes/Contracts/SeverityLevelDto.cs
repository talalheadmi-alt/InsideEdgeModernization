namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;

public sealed class SeverityLevelDto
{
    public byte SeverityLevelId { get; set; }
    public int ResponseMinutes { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string SeverityLevelDesc { get; set; } = string.Empty;
    public int ResolveMinutes { get; set; }
    public string SendResponseAlert { get; set; } = string.Empty;
    public string SendResolveAlert { get; set; } = string.Empty;
}

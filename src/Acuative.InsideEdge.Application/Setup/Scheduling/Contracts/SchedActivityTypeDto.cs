namespace Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;

public sealed class SchedActivityTypeDto
{
    public string ActivityType { get; set; } = string.Empty;
    public string ActivityDesc { get; set; } = string.Empty;
    public string WorkTimeInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string ActiveInd { get; set; } = string.Empty;
    public bool CommentsReq { get; set; }
}

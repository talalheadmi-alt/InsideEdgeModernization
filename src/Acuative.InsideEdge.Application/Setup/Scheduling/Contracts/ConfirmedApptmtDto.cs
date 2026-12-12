namespace Acuative.InsideEdge.Application.Setup.Scheduling.Contracts;

public sealed class ConfirmedApptmtDto
{
    public string ConfirmedApptmtInd { get; set; } = string.Empty;
    public string ConfirmedApptmtDesc { get; set; } = string.Empty;
    public string? DueTime { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public int? StartTimeMinutes { get; set; }
}

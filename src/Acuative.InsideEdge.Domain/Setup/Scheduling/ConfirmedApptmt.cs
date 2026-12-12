using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Scheduling;

public sealed class ConfirmedApptmt : SetupEntity, IHasActiveFlag
{
    public string ConfirmedApptmtInd { get; set; } = string.Empty;
    public string ConfirmedApptmtDesc { get; set; } = string.Empty;
    public string? DueTime { get; set; }
    public string ActiveInd { get; set; } = "Y";
    public int? StartTimeMinutes { get; set; }
}

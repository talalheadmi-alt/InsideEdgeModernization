using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Scheduling;

public sealed class SchedActivityType : SetupEntity, IHasActiveFlag
{
    public string ActivityType { get; set; } = string.Empty;
    public string ActivityDesc { get; set; } = string.Empty;
    public string WorkTimeInd { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public bool CommentsReq { get; set; } = false;
}

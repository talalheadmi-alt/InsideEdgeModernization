using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.ReferenceCodes;

public sealed class SeverityLevel : SetupEntity, IHasActiveFlag
{
    public byte SeverityLevelId { get; set; }
    public int ResponseMinutes { get; set; }
    public string ActiveInd { get; set; } = "Y";
    public string SeverityLevelDesc { get; set; } = string.Empty;
    public int ResolveMinutes { get; set; } = 0;
    public string SendResponseAlert { get; set; } = "Y";
    public string SendResolveAlert { get; set; } = "Y";
}

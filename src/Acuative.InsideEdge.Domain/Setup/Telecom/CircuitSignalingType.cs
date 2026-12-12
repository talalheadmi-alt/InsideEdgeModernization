using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Telecom;

public sealed class CircuitSignalingType : SetupEntity, IHasActiveFlag
{
    public string SignalingTypeCd { get; set; } = string.Empty;
    public string SignalingTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

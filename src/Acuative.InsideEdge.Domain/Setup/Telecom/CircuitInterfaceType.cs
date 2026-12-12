using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Telecom;

public sealed class CircuitInterfaceType : SetupEntity, IHasActiveFlag
{
    public string ConnectorTypeCd { get; set; } = string.Empty;
    public string InterfaceTypeCd { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

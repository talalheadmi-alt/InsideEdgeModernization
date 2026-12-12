using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Shipping;

public sealed class ShipToLocation : SetupEntity, IHasActiveFlag
{
    public string ShipToLocationCd { get; set; } = string.Empty;
    public string ShipToLocationDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

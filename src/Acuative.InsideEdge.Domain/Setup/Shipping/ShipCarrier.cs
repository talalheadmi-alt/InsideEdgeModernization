using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Shipping;

public sealed class ShipCarrier : SetupEntity, IHasActiveFlag
{
    public string CarrierCd { get; set; } = string.Empty;
    public string? CarrierDesc { get; set; }
    public string? CarrierWebAddr { get; set; }
    public string ActiveInd { get; set; } = "Y";
}

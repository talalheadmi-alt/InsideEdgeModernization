using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Shipping;

public sealed class ShipMethod : SetupEntity, IHasActiveFlag
{
    public string ShipCd { get; set; } = string.Empty;
    public string ShipDesc { get; set; } = string.Empty;
    public decimal DiscountPct { get; set; } = 0m;
    public byte BusinessDays { get; set; }
    public string ActiveInd { get; set; } = "Y";
    public string? CarrierCd { get; set; }
    public decimal MarkupPct { get; set; } = 0m;
}

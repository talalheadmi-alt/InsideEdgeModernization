using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup;

public sealed class CountryShipMethod : SetupEntity, IHasActiveFlag
{
    public int ShipMethodId { get; set; }
    public string Country { get; set; } = string.Empty;
    public string ShipCd { get; set; } = string.Empty;
    public byte TransitDays { get; set; } = 0;
    public decimal DiscountPct { get; set; } = 0m;
    public string ActiveInd { get; set; } = "Y";
}

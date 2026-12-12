using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Products;

public sealed class StockingStatus : SetupEntity, IHasActiveFlag
{
    public string StockingCd { get; set; } = string.Empty;
    public string StockingDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

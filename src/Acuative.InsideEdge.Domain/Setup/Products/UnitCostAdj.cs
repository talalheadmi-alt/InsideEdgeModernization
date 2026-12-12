using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Products;

public sealed class UnitCostAdj : SetupEntity, IHasActiveFlag
{
    public byte UnitCostAdjCd { get; set; }
    public string UnitCostAdjDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Products;

public sealed class ProdType : SetupEntity, IHasActiveFlag
{
    public string ProdTypeCd { get; set; } = string.Empty;
    public string ClientOwnedInd { get; set; } = string.Empty;
    public string ProdTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string EmpOrderInd { get; set; } = string.Empty;
    public string VndrOrderInd { get; set; } = string.Empty;
    public string ClientOrderInd { get; set; } = string.Empty;
    public string MaintResponseInd { get; set; } = "Y";
}

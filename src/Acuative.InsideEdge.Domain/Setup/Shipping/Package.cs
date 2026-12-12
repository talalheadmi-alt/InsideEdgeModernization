using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Shipping;

public sealed class Package : SetupEntity, IHasActiveFlag
{
    public string PackageCd { get; set; } = string.Empty;
    public string? PackageDesc { get; set; }
    public decimal MfgListPrice { get; set; }
    public decimal SalePrice { get; set; }
    public string ActiveInd { get; set; } = "Y";
    public string? Comments { get; set; }
}

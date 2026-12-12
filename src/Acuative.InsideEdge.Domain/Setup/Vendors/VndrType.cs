using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Vendors;

public sealed class VndrType : SetupEntity, IHasActiveFlag
{
    public string VndrTypeCd { get; set; } = string.Empty;
    public string VndrTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

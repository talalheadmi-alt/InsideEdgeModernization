using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Labor;

public sealed class OrderLaborType : SetupEntity, IHasActiveFlag
{
    public string OrderLaborTypeCd { get; set; } = string.Empty;
    public string OrderLaborTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

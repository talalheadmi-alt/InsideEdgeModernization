using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup;

public sealed class CountryShippingReq : SetupEntity, IHasActiveFlag
{
    public int ShippingReqId { get; set; }
    public string Country { get; set; } = string.Empty;
    public string ReqInd { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public string ActiveInd { get; set; } = "Y";
    public short LineItemNum { get; set; } = 0;
}

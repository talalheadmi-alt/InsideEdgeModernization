using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Clients;

public sealed class ClientBillingType : SetupEntity, IHasActiveFlag
{
    public string BillingTypeCd { get; set; } = string.Empty;
    public string BillingDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string BillingTypeInd { get; set; } = string.Empty;
}

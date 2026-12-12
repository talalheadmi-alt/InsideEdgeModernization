using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Clients;

public sealed class ClientBillingFreq : SetupEntity, IHasActiveFlag
{
    public string BillingFreq { get; set; } = string.Empty;
    public string BillingFreqDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string BillingTypeInd { get; set; } = string.Empty;
    public short? BillingMo { get; set; }
}

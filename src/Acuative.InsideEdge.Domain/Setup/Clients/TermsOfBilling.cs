using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Clients;

public sealed class TermsOfBilling : SetupEntity, IHasActiveFlag
{
    public string TermsCd { get; set; } = string.Empty;
    public string TermsCdDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

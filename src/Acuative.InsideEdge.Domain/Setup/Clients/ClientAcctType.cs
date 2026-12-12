using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Clients;

public sealed class ClientAcctType : SetupEntity, IHasActiveFlag
{
    public string AcctTypeCd { get; set; } = string.Empty;
    public string AcctTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string? GlAcctTypeCd { get; set; }
}

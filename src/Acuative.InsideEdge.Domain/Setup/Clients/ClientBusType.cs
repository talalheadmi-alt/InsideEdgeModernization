using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Clients;

public sealed class ClientBusType : SetupEntity, IHasActiveFlag
{
    public string BusTypeCd { get; set; } = string.Empty;
    public string BusTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

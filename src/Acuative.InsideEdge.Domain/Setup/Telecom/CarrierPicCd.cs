using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Telecom;

public sealed class CarrierPicCd : SetupEntity, IHasActiveFlag
{
    public int CarrierId { get; set; }
    public string PicCd { get; set; } = string.Empty;
    public string? PicCdDesc { get; set; }
    public string ActiveInd { get; set; } = "Y";
}

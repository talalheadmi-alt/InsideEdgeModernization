using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Labor;

public sealed class LaborType : SetupEntity, IHasActiveFlag
{
    public string LaborTypeCd { get; set; } = string.Empty;
    public string LaborTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

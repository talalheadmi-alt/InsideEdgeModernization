using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Labor;

public sealed class LaborClass : SetupEntity, IHasActiveFlag
{
    public string LaborClassCd { get; set; } = string.Empty;
    public string LaborClassDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

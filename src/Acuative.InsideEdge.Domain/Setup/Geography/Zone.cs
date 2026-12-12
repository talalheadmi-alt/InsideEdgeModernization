using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Geography;

public sealed class Zone : SetupEntity, IHasActiveFlag
{
    public short ZoneId { get; set; }
    public string ZoneDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string? EmpInd { get; set; }
    public string? SiteInd { get; set; }
    public string? OrdersInd { get; set; }
}

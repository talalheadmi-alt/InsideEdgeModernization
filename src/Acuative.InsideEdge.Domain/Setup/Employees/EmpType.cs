using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Employees;

public sealed class EmpType : SetupEntity, IHasActiveFlag
{
    public string EmpTypeCd { get; set; } = string.Empty;
    public string EmpTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string ZoneReqInd { get; set; } = string.Empty;
    public string? DispatchZoneReqInd { get; set; }
}

using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Employees;

public sealed class EmpTitle : SetupEntity, IHasActiveFlag
{
    public string EmpTitleCd { get; set; } = string.Empty;
    public string EmpTitleDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Employees;

public sealed class Department : SetupEntity, IHasActiveFlag
{
    public string DeptId { get; set; } = string.Empty;
    public string DeptDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Employees;

public sealed class EmpSkillSet : SetupEntity, IHasActiveFlag
{
    public string EmpSkillCd { get; set; } = string.Empty;
    public string EmpSkillDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

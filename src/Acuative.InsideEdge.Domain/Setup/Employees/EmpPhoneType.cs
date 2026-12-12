using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Employees;

public sealed class EmpPhoneType : SetupEntity, IHasActiveFlag
{
    public string EmpPhoneTypeCd { get; set; } = string.Empty;
    public string EmpPhoneTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

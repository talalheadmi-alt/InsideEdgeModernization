using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Payroll;

public sealed class Compensation : SetupEntity, IHasActiveFlag
{
    public string CompCd { get; set; } = string.Empty;
    public string? CompDesc { get; set; }
    public decimal CompAmt { get; set; } = 0m;
    public string ActiveInd { get; set; } = "Y";
}

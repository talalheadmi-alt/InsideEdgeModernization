using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Employees;

public sealed class CorpCreditCards : SetupEntity, IHasActiveFlag
{
    public string CreditCardTypeCd { get; set; } = string.Empty;
    public string CreditCardDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class CorpCreditCardsDto
{
    public string CreditCardTypeCd { get; set; } = string.Empty;
    public string CreditCardDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

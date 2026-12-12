namespace Acuative.InsideEdge.Application.Setup.Payroll.Contracts;

public sealed class CompensationDto
{
    public string CompCd { get; set; } = string.Empty;
    public string? CompDesc { get; set; }
    public decimal CompAmt { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

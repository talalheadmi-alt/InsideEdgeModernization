namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class StockingStatusDto
{
    public string StockingCd { get; set; } = string.Empty;
    public string StockingDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

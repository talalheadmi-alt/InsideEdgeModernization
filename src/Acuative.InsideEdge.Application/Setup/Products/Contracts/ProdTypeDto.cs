namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class ProdTypeDto
{
    public string ProdTypeCd { get; set; } = string.Empty;
    public string ClientOwnedInd { get; set; } = string.Empty;
    public string ProdTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public string EmpOrderInd { get; set; } = string.Empty;
    public string VndrOrderInd { get; set; } = string.Empty;
    public string ClientOrderInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string MaintResponseInd { get; set; } = string.Empty;
}

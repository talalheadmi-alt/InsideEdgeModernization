namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class PackageDto
{
    public string PackageCd { get; set; } = string.Empty;
    public string? PackageDesc { get; set; }
    public decimal MfgListPrice { get; set; }
    public decimal SalePrice { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

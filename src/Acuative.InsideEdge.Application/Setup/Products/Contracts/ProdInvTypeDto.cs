namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class ProdInvTypeDto
{
    public string ProdInvTypeCd { get; set; } = string.Empty;
    public string ProdInvTypeDesc { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

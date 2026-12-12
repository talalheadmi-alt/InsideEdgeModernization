namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class ProdMktValFactorDto
{
    public short TermYear { get; set; }
    public decimal Rate { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

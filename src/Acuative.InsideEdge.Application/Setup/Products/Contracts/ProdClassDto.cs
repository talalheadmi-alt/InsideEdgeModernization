namespace Acuative.InsideEdge.Application.Setup.Products.Contracts;

public sealed class ProdClassDto
{
    public string ProdClassCd { get; set; } = string.Empty;
    public short ProdSkillLevel { get; set; }
    public string ProdClassDesc { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string? CiTypeDesc { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
}

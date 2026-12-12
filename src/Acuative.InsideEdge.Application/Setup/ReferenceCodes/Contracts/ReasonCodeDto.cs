namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;

public sealed class ReasonCodeDto
{
    public string ReasonCd { get; set; } = string.Empty;
    public string ReasonCdType { get; set; } = string.Empty;
    public string ReasonDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string CommentsReqInd { get; set; } = string.Empty;
    public string? ReasonCdCategory { get; set; }
    public string? ReasonCdSubcategory { get; set; }
    public int? ClientId { get; set; }
    public string? ContractCd { get; set; }
    public string? ClientUid { get; set; }
    public int? SortOrder { get; set; }
}

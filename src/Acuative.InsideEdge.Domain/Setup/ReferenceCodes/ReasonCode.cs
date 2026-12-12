using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.ReferenceCodes;

public sealed class ReasonCode : SetupEntity, IHasActiveFlag
{
    public string ReasonCd { get; set; } = string.Empty;
    public string ReasonCdType { get; set; } = string.Empty;
    public string ReasonDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string CommentsReqInd { get; set; } = string.Empty;
    public string? ReasonCdCategory { get; set; }
    public string? ReasonCdSubcategory { get; set; }
    public int? ClientId { get; set; }
    public string? ContractCd { get; set; }
    public string? ClientUid { get; set; }
    public int? SortOrder { get; set; }
}

using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.ReferenceCodes;

public sealed class Status : SetupEntity, IHasActiveFlag
{
    public string StatusCd { get; set; } = string.Empty;
    public string StatusTypeInd { get; set; } = string.Empty;
    public string StatusDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string TableName { get; set; } = string.Empty;
    public int? SortOrder { get; set; }
}

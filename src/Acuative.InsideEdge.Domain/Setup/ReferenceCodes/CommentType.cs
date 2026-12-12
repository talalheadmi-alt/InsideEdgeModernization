using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.ReferenceCodes;

public sealed class CommentType : SetupEntity, IHasActiveFlag
{
    public string CommentTypeCd { get; set; } = string.Empty;
    public string CommentTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string ProgramInd { get; set; } = string.Empty;
}

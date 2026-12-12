using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.ReferenceCodes;

public sealed class ContactType : SetupEntity, IHasActiveFlag
{
    public string ContactTypeCd { get; set; } = string.Empty;
    public string ContactTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
}

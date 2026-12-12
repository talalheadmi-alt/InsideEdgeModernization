using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Products;

public sealed class ProdClass : SetupEntity, IHasActiveFlag
{
    public string ProdClassCd { get; set; } = string.Empty;
    public short ProdSkillLevel { get; set; }
    public string ProdClassDesc { get; set; } = string.Empty;
    public string? CiTypeDesc { get; set; }
    public string ActiveInd { get; set; } = "Y";
}

using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Products;

public sealed class ProdMktValFactor : SetupEntity, IHasActiveFlag
{
    public short TermYear { get; set; }
    public decimal Rate { get; set; }
    public string ActiveInd { get; set; } = "Y";
}

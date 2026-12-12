using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Inventory;

public sealed class WhseBin : SetupEntity, IHasActiveFlag
{
    public int WhseId { get; set; }
    public string Rack { get; set; } = string.Empty;
    public byte Upright { get; set; }
    public string Shelf { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public string ActiveInd { get; set; } = "Y";
}

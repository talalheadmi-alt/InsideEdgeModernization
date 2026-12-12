namespace Acuative.InsideEdge.Domain.Setup.Inventory;

public sealed class Bin : SetupEntity
{
    public string Rack { get; set; } = string.Empty;
    public byte Upright { get; set; }
    public string Shelf { get; set; } = string.Empty;
    public string? Comments { get; set; }
}

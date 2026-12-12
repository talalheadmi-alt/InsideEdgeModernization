namespace Acuative.InsideEdge.Application.Setup.Inventory.Contracts;

public sealed class BinDto
{
    public string Rack { get; set; } = string.Empty;
    public byte Upright { get; set; }
    public string Shelf { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

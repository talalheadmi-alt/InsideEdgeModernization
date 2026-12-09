namespace Acuative.InsideEdge.Application.Setup.Contracts;

public sealed class WhseBinDto
{
    public int WhseId { get; set; }
    public string Rack { get; set; } = string.Empty;
    public byte Upright { get; set; }
    public string Shelf { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string ActiveInd { get; set; } = string.Empty;
}

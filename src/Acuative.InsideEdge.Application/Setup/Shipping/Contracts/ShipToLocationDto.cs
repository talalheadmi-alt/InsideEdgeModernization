namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class ShipToLocationDto
{
    public string ShipToLocationCd { get; set; } = string.Empty;
    public string ShipToLocationDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

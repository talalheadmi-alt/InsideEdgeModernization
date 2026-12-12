namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class ShipCarrierDto
{
    public string CarrierCd { get; set; } = string.Empty;
    public string? CarrierDesc { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string? CarrierWebAddr { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
}

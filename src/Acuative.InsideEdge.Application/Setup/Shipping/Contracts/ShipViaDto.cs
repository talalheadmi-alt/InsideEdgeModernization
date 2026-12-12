namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class ShipViaDto
{
    public string ContractCd { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public string CarrierCd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

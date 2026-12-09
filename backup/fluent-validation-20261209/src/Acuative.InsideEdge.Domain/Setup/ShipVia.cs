namespace Acuative.InsideEdge.Domain.Setup;

public sealed class ShipVia : SetupEntity
{
    public string ContractCd { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public string CarrierCd { get; set; } = string.Empty;
}

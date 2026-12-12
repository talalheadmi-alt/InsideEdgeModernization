namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class CountryShipMethodDto
{
    public int ShipMethodId { get; set; }
    public string Country { get; set; } = string.Empty;
    public string ShipCd { get; set; } = string.Empty;
    public byte TransitDays { get; set; }
    public decimal DiscountPct { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

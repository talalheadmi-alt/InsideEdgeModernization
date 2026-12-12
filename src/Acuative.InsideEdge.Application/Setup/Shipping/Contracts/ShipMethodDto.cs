namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class ShipMethodDto
{
    public string ShipCd { get; set; } = string.Empty;
    public string ShipDesc { get; set; } = string.Empty;
    public decimal DiscountPct { get; set; }
    public byte BusinessDays { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string? CarrierCd { get; set; }
    public decimal MarkupPct { get; set; }
}

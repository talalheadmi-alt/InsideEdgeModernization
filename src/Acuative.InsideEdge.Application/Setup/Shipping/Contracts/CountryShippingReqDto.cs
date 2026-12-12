namespace Acuative.InsideEdge.Application.Setup.Shipping.Contracts;

public sealed class CountryShippingReqDto
{
    public int ShippingReqId { get; set; }
    public string Country { get; set; } = string.Empty;
    public string ReqInd { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public short LineItemNum { get; set; }
}

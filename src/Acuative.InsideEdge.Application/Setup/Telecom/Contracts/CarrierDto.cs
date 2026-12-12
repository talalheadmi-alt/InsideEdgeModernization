namespace Acuative.InsideEdge.Application.Setup.Telecom.Contracts;

public sealed class CarrierDto
{
    public int CarrierId { get; set; }
    public string CarrierName { get; set; } = string.Empty;
    public string CarrierCountry { get; set; } = string.Empty;
    public string? CarrierAddr1 { get; set; }
    public string? CarrierAddr2 { get; set; }
    public string? CarrierCity { get; set; }
    public string? CarrierState { get; set; }
    public string? CarrierZip { get; set; }
    public string? CarrierPhoneNum { get; set; }
    public string? CarrierPhoneExt { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string? TextMsgAddr { get; set; }
}

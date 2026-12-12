namespace Acuative.InsideEdge.Domain.Setup.Telecom;

public sealed class Carrier : SetupEntity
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
    public string? TextMsgAddr { get; set; }
}

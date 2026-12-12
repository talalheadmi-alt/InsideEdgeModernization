namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class ClientBillingFreqDto
{
    public string BillingFreq { get; set; } = string.Empty;
    public string BillingFreqDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public string BillingTypeInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public short? BillingMo { get; set; }
}

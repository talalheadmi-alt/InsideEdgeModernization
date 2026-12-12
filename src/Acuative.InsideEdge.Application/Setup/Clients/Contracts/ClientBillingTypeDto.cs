namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class ClientBillingTypeDto
{
    public string BillingTypeCd { get; set; } = string.Empty;
    public string BillingDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string BillingTypeInd { get; set; } = string.Empty;
}

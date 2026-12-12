namespace Acuative.InsideEdge.Application.Setup.Vendors.Contracts;

public sealed class VndrTypeDto
{
    public string VndrTypeCd { get; set; } = string.Empty;
    public string VndrTypeDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

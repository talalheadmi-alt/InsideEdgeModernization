namespace Acuative.InsideEdge.Application.Setup.Geography.Contracts;

public sealed class ZoneDto
{
    public short ZoneId { get; set; }
    public string ZoneDesc { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string? EmpInd { get; set; }
    public string? SiteInd { get; set; }
    public string? OrdersInd { get; set; }
}

namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.fips (legacy table, all columns).</summary>
internal sealed class Fips
{
    public string Code { get; set; } = null!;
    public string County { get; set; } = null!;
    public short Zone { get; set; }
    public short SalesZone { get; set; }
    public short HoursPastGmt { get; set; }
    public string DayLightSavingIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string? State { get; set; }
}

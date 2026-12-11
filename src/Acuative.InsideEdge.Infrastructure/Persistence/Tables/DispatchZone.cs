namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.dispatch_zone (legacy table, all columns).</summary>
internal sealed class DispatchZone
{
    public short Zone { get; set; }
    public string DispatchZoneDescription { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}

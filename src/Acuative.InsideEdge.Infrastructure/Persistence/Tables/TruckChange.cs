namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.truck_chg (legacy table, all columns).</summary>
internal sealed class TruckChange
{
    public int TruckId { get; set; }
    public DateTime AssignDateTime { get; set; }
    public int? ToEmployeeId { get; set; }
    public int? FromEmployeeId { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}

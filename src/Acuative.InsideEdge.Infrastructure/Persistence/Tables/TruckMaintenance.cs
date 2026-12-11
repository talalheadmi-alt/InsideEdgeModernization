namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.truck_maint (legacy table, all columns).</summary>
internal sealed class TruckMaintenance
{
    public DateTime MaintenanceDateTime { get; set; }
    public int TruckId { get; set; }
    public decimal MaintenanceAmount { get; set; }
    public int? Mileage { get; set; }
    public string? ServicedBy { get; set; }
    public string? Comments { get; set; }
    public int? ApprovedBy { get; set; }
    public string? TruckPo { get; set; }
    public int? EmployeeId { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}

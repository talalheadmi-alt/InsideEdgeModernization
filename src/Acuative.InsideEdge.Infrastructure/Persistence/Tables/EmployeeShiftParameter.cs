namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_shift_param (legacy table, all columns).</summary>
internal sealed class EmployeeShiftParameter
{
    public int EmployeeId { get; set; }
    public decimal TravelToHours { get; set; }
    public decimal TravelFromHours { get; set; }
    public decimal TravelMaximumHours { get; set; }
    public string StartTime { get; set; } = null!;
    public string EndTime { get; set; } = null!;
    public decimal SnapTimeHours { get; set; }
    public decimal CostKilometer { get; set; }
    public decimal CostHours { get; set; }
    public decimal CostOvertime { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public decimal AlternateTravelToHours { get; set; }
    public decimal OvertimeHours { get; set; }
}

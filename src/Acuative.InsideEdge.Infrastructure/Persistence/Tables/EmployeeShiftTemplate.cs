namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_shift_template (legacy table, all columns).</summary>
internal sealed class EmployeeShiftTemplate
{
    public int EmployeeShiftId { get; set; }
    public int EmployeeId { get; set; }
    public DateTime ScheduleStartDate { get; set; }
    public DateTime? ScheduleEndDate { get; set; }
    public string Recurrence { get; set; } = null!;
    public string StartTime { get; set; } = null!;
    public string EndTime { get; set; } = null!;
    public decimal TravelToHours { get; set; }
    public decimal TravelFromHours { get; set; }
    public decimal TravelMaximumHours { get; set; }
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

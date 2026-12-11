namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_shift_recurrence (legacy table, all columns).</summary>
internal sealed class EmployeeShiftRecurrence
{
    public string Recurrence { get; set; } = null!;
    public string RecurrenceDescription { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}

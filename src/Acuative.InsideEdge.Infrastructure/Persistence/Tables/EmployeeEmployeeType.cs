namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_emp_type (legacy table, all columns).</summary>
internal sealed class EmployeeEmployeeType
{
    public string EmployeeTypeCode { get; set; } = null!;
    public int EmployeeId { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}

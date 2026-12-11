namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_zip (legacy table, all columns).</summary>
internal sealed class EmployeeZip
{
    public string Zip { get; set; } = null!;
    public string State { get; set; } = null!;
    public int EmployeeId { get; set; }
    public string? Fips { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}

namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.vndr_emp (legacy table, all columns).</summary>
internal sealed class VendorEmployee
{
    public int VendorId { get; set; }
    public int EmployeeId { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}

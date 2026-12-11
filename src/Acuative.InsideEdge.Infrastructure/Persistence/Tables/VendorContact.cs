namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.vndr_contact (legacy table, all columns).</summary>
internal sealed class VendorContact
{
    public int ContactId { get; set; }
    public int VendorId { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}

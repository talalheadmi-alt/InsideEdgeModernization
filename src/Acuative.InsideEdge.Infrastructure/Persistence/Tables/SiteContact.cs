namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.site_contact (legacy table, all columns).</summary>
internal sealed class SiteContact
{
    public int SiteId { get; set; }
    public int ContactId { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
}

namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.app_lookup (legacy table, all columns).</summary>
internal sealed class AppLookup
{
    public int LookupId { get; set; }
    public string GroupName { get; set; } = null!;
    public string? LookupValue { get; set; }
    public string? LookupDescription { get; set; }
    public int SequenceNumber { get; set; }
    public string ActiveIndicator { get; set; } = null!;
    public string? Comments { get; set; }
    public string? ColumnRef { get; set; }
    public int? LastUpdateUserId { get; set; }
    public DateTime? LastUpdateDateTime { get; set; }
    public byte[]? RowVersion { get; set; }
}

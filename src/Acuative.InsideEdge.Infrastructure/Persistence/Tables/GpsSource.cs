namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.gps_source (legacy table, all columns).</summary>
internal sealed class GpsSource
{
    public string GpsSourceCode { get; set; } = null!;
    public string SourceDescription { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public short GuiSequence { get; set; }
}

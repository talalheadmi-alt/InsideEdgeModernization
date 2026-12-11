namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.zipcode_canada (legacy table, all columns).</summary>
internal sealed class ZipCodeCanada
{
    public string Zip { get; set; } = null!;
    public string State { get; set; } = null!;
    public string City { get; set; } = null!;
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? TimeZone { get; set; }
    public string? DaylightSavingTime { get; set; }
    public string? Overlay { get; set; }
    public byte? ResponseTime { get; set; }
    public short? Zone { get; set; }
    public string? AreaCode { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public short? DispatchZone { get; set; }
}

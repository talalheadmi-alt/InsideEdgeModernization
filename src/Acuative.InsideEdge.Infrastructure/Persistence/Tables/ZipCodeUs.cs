namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.zipcode_us (legacy table, all columns).</summary>
internal sealed class ZipCodeUs
{
    public string Zip { get; set; } = null!;
    public string State { get; set; } = null!;
    public string City { get; set; } = null!;
    public string Fips { get; set; } = null!;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public string AreaCode { get; set; } = null!;
    public byte? ResponseTime { get; set; }
    public byte? OpsResponseTime { get; set; }
    public string? LastLine { get; set; }
    public string ActiveIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public short? DispatchZone { get; set; }
    public short? Zone { get; set; }
    public int? TravelLevel { get; set; }
}

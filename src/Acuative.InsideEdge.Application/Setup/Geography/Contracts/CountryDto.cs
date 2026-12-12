namespace Acuative.InsideEdge.Application.Setup.Geography.Contracts;

public sealed class CountryDto
{
    public string CountryCode { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = string.Empty;
    public string? ZipMask { get; set; }
    public string? PhoneMask { get; set; }
    public string? UsTerritoryInd { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public long PhoneLen { get; set; }
    public string StateReqInd { get; set; } = string.Empty;
    public string? PhoneCode { get; set; }
    public string? RegionCd { get; set; }
}

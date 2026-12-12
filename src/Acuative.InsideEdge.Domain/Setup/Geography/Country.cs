using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.Geography;

public sealed class Country : SetupEntity, IHasActiveFlag
{
    public string CountryCode { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
    public string ActiveInd { get; set; } = "Y";
    public string? ZipMask { get; set; }
    public string? PhoneMask { get; set; }
    public string? UsTerritoryInd { get; set; }
    public long PhoneLen { get; set; }
    public string StateReqInd { get; set; } = "N";
    public string? PhoneCode { get; set; }
    public string? RegionCd { get; set; }
}

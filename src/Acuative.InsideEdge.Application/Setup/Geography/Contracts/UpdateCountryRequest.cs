using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Geography.Contracts;

public sealed class UpdateCountryRequest
{
    [Required, StringLength(35)]
    public string? CountryName { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [StringLength(20)]
    public string? ZipMask { get; set; }

    [StringLength(20)]
    public string? PhoneMask { get; set; }

    [StringLength(1)]
    public string? UsTerritoryInd { get; set; }

    [StringLength(1)]
    public string? StateReqInd { get; set; }

    [StringLength(10)]
    public string? PhoneCode { get; set; }

    [StringLength(5)]
    public string? RegionCd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}

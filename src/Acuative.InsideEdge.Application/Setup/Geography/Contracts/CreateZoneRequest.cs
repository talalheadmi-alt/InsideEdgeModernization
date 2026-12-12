using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Geography.Contracts;

public sealed class CreateZoneRequest
{
    [Required]
    public short? ZoneId { get; set; }

    [Required, StringLength(50)]
    public string? ZoneDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [StringLength(1)]
    public string? EmpInd { get; set; }

    [StringLength(1)]
    public string? SiteInd { get; set; }

    [StringLength(1)]
    public string? OrdersInd { get; set; }
}

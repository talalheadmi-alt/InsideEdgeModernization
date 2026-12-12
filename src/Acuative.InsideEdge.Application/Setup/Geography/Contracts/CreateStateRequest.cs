using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.Application.Setup.Geography.Contracts;

public sealed class CreateStateRequest
{
    [Required, StringLength(2)]
    public string? StateCode { get; set; }

    [Required, StringLength(35)]
    public string? StateName { get; set; }

    [Required, StringLength(3)]
    public string? Country { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    public short? Zone { get; set; }

    [StringLength(1)]
    public string? LatLongInd { get; set; }

    [DecimalPrecision(8, 4)]
    public decimal? LatLongLineNum { get; set; }

    public short? ZoneGtLatLongLineNum { get; set; }

    public short? ZoneLeLatLongLineNum { get; set; }

    [Required, StringLength(1)]
    public string? TaxableServiceInd { get; set; }

    [Required, StringLength(1)]
    public string? TaxableProdInd { get; set; }

    [Required, StringLength(1)]
    public string? TaxableMaintInd { get; set; }

    [Required, StringLength(1)]
    public string? TaxableFreightInd { get; set; }
}

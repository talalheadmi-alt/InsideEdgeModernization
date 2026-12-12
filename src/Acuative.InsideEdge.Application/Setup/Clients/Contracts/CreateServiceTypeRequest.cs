using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class CreateServiceTypeRequest
{
    [Required, StringLength(3)]
    public string? ServiceTypeCd { get; set; }

    [Required, StringLength(50)]
    public string? ServiceTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(1)]
    public string? CommonInd { get; set; }

    [Required, StringLength(1)]
    public string? ReportableInd { get; set; }

    [Required, StringLength(1)]
    public string? MaintInd { get; set; }

    [StringLength(3)]
    public string? GlServiceCd { get; set; }

    [Required, StringLength(1)]
    public string? TktTypeInd { get; set; }

    [StringLength(1)]
    public string? AutoRmaInd { get; set; }

    [StringLength(1)]
    public string? StagingInd { get; set; }

    [Required, StringLength(1)]
    public string? MaintResponseInd { get; set; }

    [Required, StringLength(1)]
    public string? EmpOrderInd { get; set; }

    [Required, StringLength(1)]
    public string? VndrOrderInd { get; set; }

    [Required, StringLength(1)]
    public string? ClientOrderInd { get; set; }

    [StringLength(1)]
    public string? EngineeringInd { get; set; }

    [StringLength(1)]
    public string? BillableInd { get; set; }

    [StringLength(1)]
    public string? St360ValidInd { get; set; }

    public int? St360BaseValue { get; set; }

    public int? St360MaxValue { get; set; }

    public short? St360AgingFactor { get; set; }

    [StringLength(1)]
    public string? InternalTktInd { get; set; }

    [StringLength(1)]
    public string? CoordInd { get; set; }

    [StringLength(20)]
    public string? TaxCdType { get; set; }

    public bool? ClientPortalUpdateTkt { get; set; }

    [StringLength(3)]
    public string? CommentTypePrefix { get; set; }

    [StringLength(1)]
    public string? ImplInd { get; set; }

    [StringLength(1)]
    public string? RemoteImplInd { get; set; }

    [StringLength(1)]
    public string? AllowDispatchInd { get; set; }

    [StringLength(1)]
    public string? AllowRemoteInd { get; set; }

    [StringLength(3)]
    public string? DefOrderLaborTypeCd { get; set; }
}

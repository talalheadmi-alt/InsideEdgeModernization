using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Clients.Contracts;

public sealed class CreateContractCoverageRequest
{
    [Required, StringLength(3)]
    public string? ContractCoverCd { get; set; }

    [Required, StringLength(50)]
    public string? ContractCoverageDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [StringLength(10)]
    public string? ResponseTimeDesc { get; set; }

    [StringLength(30)]
    public string? SpareDesc { get; set; }

    [StringLength(10)]
    public string? LaborProvided { get; set; }

    [StringLength(1)]
    public string? MonitoringInd { get; set; }

    [StringLength(1)]
    public string? DepotInd { get; set; }

    [Required, StringLength(1)]
    public string? ProdInd { get; set; }

    [StringLength(3)]
    public string? ResponseTimeCd { get; set; }

    [StringLength(20)]
    public string? CoverageHrs { get; set; }

    [StringLength(20)]
    public string? CoverageDays { get; set; }

    [StringLength(20)]
    public string? TacSupport { get; set; }

    [StringLength(20)]
    public string? SpareResponsibility { get; set; }

    [StringLength(20)]
    public string? ManagedServiceInd { get; set; }

    [StringLength(1)]
    public string? FieldServiceInd { get; set; }

    [StringLength(1)]
    public string? SoftwareInd { get; set; }

    [StringLength(1)]
    public string? RemoteMacInd { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;

public sealed class UpdateCcRptProjectStatusRequest
{
    [Required, StringLength(18)]
    public string? ContractCd { get; set; }

    [Required]
    public int? ClientId { get; set; }

    [Required, StringLength(1500)]
    public string? ToEmail { get; set; }

    [StringLength(250)]
    public string? BccEmail { get; set; }

    [Required, StringLength(1)]
    public string? RptFreq { get; set; }

    [Required, StringLength(15)]
    public string? RptFormat { get; set; }

    [Required, StringLength(4)]
    public string? EmpTypeCd { get; set; }

    public int? EmpId { get; set; }

    [Required]
    public short? ByZone { get; set; }

    [Required, StringLength(3)]
    public string? ByState { get; set; }

    [Required]
    public byte? OutputDetail { get; set; }

    public short? DailyRpt { get; set; }

    [StringLength(300)]
    public string? Comments { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;

/// <summary>One Client Inventory report subscription. [NotMapped] properties are display values filled by the read repository.</summary>
public sealed class CcRptClientInventoryDto
{
    public int RecordId { get; set; }

    public int ClientId { get; set; }

    public string? ContractCd { get; set; }

    public string ToEmail { get; set; } = string.Empty;

    public string? BccEmail { get; set; }

    public string RptFreq { get; set; } = string.Empty;

    public string RptFormat { get; set; } = string.Empty;

    public int IncludeSubWhse { get; set; }

    public int ReportType { get; set; }

    public int IncludeField { get; set; }

    public int IncludeVendor { get; set; }

    public int IncludeClientPo { get; set; }

    public int OnlyShortages { get; set; }

    public string? AppAttributes { get; set; }

    public int ExcelFriendly { get; set; }

    public string? Comments { get; set; }

    public string ActiveInd { get; set; } = string.Empty;

    public int LastUpdateUserId { get; set; }

    public DateTime LastUpdateDt { get; set; }

    public byte[] RowVersion { get; set; } = [];

    /// <summary>client.client_name of <see cref="ClientId"/>.</summary>
    [NotMapped]
    public string? ClientName { get; set; }

    /// <summary>"{emp_id} - {Last}, {First}" of <see cref="LastUpdateUserId"/>.</summary>
    [NotMapped]
    public string? LastUpdateUserName { get; set; }
}

/// <summary>The fields create and update of a Client Inventory report share.</summary>
public interface ICcRptClientInventoryRequest : IAutomatedReportRequest
{
    int? IncludeSubWhse { get; set; }

    int? IncludeField { get; set; }

    int? IncludeVendor { get; set; }

    int? IncludeClientPo { get; set; }

    int? OnlyShortages { get; set; }
}

/// <summary>New Client Inventory report. Flags are 0/1; missing flags get the column defaults (include field 1, others 0).</summary>
public sealed class CreateCcRptClientInventoryRequest : ICcRptClientInventoryRequest
{
    [Required]
    public int? ClientId { get; set; }

    [StringLength(2800)]
    public string? ContractCd { get; set; }

    [Required, StringLength(1500)]
    public string? ToEmail { get; set; }

    [StringLength(250)]
    public string? BccEmail { get; set; }

    [Required, StringLength(1)]
    public string? RptFreq { get; set; }

    [Required, StringLength(15)]
    public string? RptFormat { get; set; }

    public int? IncludeSubWhse { get; set; }

    public int? ReportType { get; set; }

    public int? IncludeField { get; set; }

    public int? IncludeVendor { get; set; }

    public int? IncludeClientPo { get; set; }

    public int? OnlyShortages { get; set; }

    [StringLength(30)]
    public string? AppAttributes { get; set; }

    public int? ExcelFriendly { get; set; }

    [StringLength(300)]
    public string? Comments { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}

/// <summary>Changes to a Client Inventory report (the record id is in the route). Send the rowVersion you read.</summary>
public sealed class UpdateCcRptClientInventoryRequest : ICcRptClientInventoryRequest
{
    [Required]
    public int? ClientId { get; set; }

    [StringLength(2800)]
    public string? ContractCd { get; set; }

    [Required, StringLength(1500)]
    public string? ToEmail { get; set; }

    [StringLength(250)]
    public string? BccEmail { get; set; }

    [Required, StringLength(1)]
    public string? RptFreq { get; set; }

    [Required, StringLength(15)]
    public string? RptFormat { get; set; }

    public int? IncludeSubWhse { get; set; }

    public int? ReportType { get; set; }

    public int? IncludeField { get; set; }

    public int? IncludeVendor { get; set; }

    public int? IncludeClientPo { get; set; }

    public int? OnlyShortages { get; set; }

    [StringLength(30)]
    public string? AppAttributes { get; set; }

    public int? ExcelFriendly { get; set; }

    [StringLength(300)]
    public string? Comments { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}

using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.AutomatedReports;

/// <summary>
/// dbo.cc_rpt_client_receiving: one Client Receiving report subscription (legacy MaintainUnified, ClientReceivingReport mode).
/// Like the inventory report, DELETE removes the row (usp_CcRptClientReceiving_d) and active_ind is an editable flag.
/// </summary>
public sealed class CcRptClientReceiving : SetupEntity
{
    public int RecordId { get; set; }

    public int ClientId { get; set; }

    /// <summary>Sub-client ids separated by ','; null means every sub-client.</summary>
    public string? SubclientId { get; set; }

    /// <summary>Contract codes separated by ','; null means every contract.</summary>
    public string? ContractCd { get; set; }

    public string ToEmail { get; set; } = string.Empty;

    public string? BccEmail { get; set; }

    public string RptFreq { get; set; } = string.Empty;

    public string RptFormat { get; set; } = string.Empty;

    public int IncludeRma { get; set; } = 1;

    public int ReportType { get; set; }

    public string? AppAttributes { get; set; }

    public int ExcelFriendly { get; set; }

    public string? Comments { get; set; }

    public string ActiveInd { get; set; } = ActiveFlag.Yes;
}

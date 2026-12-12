using Acuative.InsideEdge.Domain.Common;

namespace Acuative.InsideEdge.Domain.Setup.AutomatedReports;

/// <summary>
/// dbo.cc_rpt_client_inventory: one Client Inventory report subscription (legacy MaintainUnified, ClientInventoryReport mode).
/// The legacy screen deletes rows (usp_cc_rpt_client_inventory_d) and also has an Active check box, so this entity does
/// not implement IHasActiveFlag: DELETE removes the row, active_ind is an ordinary editable flag.
/// </summary>
public sealed class CcRptClientInventory : SetupEntity
{
    public int RecordId { get; set; }

    public int ClientId { get; set; }

    /// <summary>Contract codes separated by ',' (the report daemon splits them with fn_split); null means every contract.</summary>
    public string? ContractCd { get; set; }

    /// <summary>E-mail addresses separated by ';'.</summary>
    public string ToEmail { get; set; } = string.Empty;

    public string? BccEmail { get; set; }

    public string RptFreq { get; set; } = string.Empty;

    public string RptFormat { get; set; } = string.Empty;

    public int IncludeSubWhse { get; set; }

    public int ReportType { get; set; }

    public int IncludeField { get; set; } = 1;

    public int IncludeVendor { get; set; }

    public int IncludeClientPo { get; set; }

    public int OnlyShortages { get; set; }

    /// <summary>Up to three serial attributes "templateId-attributeId" separated by ','.</summary>
    public string? AppAttributes { get; set; }

    public int ExcelFriendly { get; set; }

    public string? Comments { get; set; }

    public string ActiveInd { get; set; } = ActiveFlag.Yes;
}

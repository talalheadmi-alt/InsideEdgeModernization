namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;

/// <summary>The fields the Client Inventory and Client Receiving report requests share (legacy MaintainUnified grid columns).</summary>
public interface IAutomatedReportRequest
{
    int? ClientId { get; set; }

    string? ContractCd { get; set; }

    string? ToEmail { get; set; }

    string? BccEmail { get; set; }

    string? RptFreq { get; set; }

    string? RptFormat { get; set; }

    int? ReportType { get; set; }

    string? AppAttributes { get; set; }

    int? ExcelFriendly { get; set; }

    string? Comments { get; set; }

    string? ActiveInd { get; set; }
}

/// <summary>A value and its text for a dropdown.</summary>
public sealed record CodeOption(string Value, string Label);

/// <summary>An app_lookup row (group RptClInv_RptType, RptClInv_Shortage, RptClRecv_RptType), ordered by seq_num.</summary>
public sealed record AppLookupOption(int Value, string Label);

/// <summary>A client of the legacy client list (all clients, as GetClientList returned them).</summary>
public sealed record ReportClientOption(int ClientId, string ClientName, string ActiveInd);

/// <summary>A contract of a client whose end date is in the future (the legacy contract picker filter).</summary>
public sealed record ReportContractOption(int ClientId, string ContractCd, string? ContractName, DateTime EndDt);

/// <summary>An active sub-client of a client ("{id} - {name}" in the legacy picker).</summary>
public sealed record ReportSubclientOption(int SubclientId, string SubclientName);

/// <summary>An active serial attribute: Id is "{template_id}-{attribute_id}", Label "{template_name} - {attribute_name}".</summary>
public sealed record SerialAttributeOption(string Id, string Label);

/// <summary>What the signed-in user may do on a report screen besides View/Update.</summary>
/// <param name="AllowMultipleContracts">
/// Update on the legacy sub-form permission (AllowMultipleContracts / ReceivingAllowMultipleContracts): the contract is
/// optional and several can be picked. Without it exactly one contract is required.
/// </param>
public sealed record AutomatedReportOptions(bool AllowMultipleContracts);

/// <summary>Fixed lists of the legacy screens (BusinessData.xml, tables CLNINVFREQ and CLNINVTYPE, in SEQ_NUM order).</summary>
public static class AutomatedReportLists
{
    /// <summary>Most serial attributes the legacy picker allows (MaxItems = 3).</summary>
    public const int MaxSerialAttributes = 3;

    /// <summary>CLNINVFREQ: VALUE_MEMBER is stored in rpt_freq.</summary>
    public static IReadOnlyList<CodeOption> Frequencies { get; } =
    [
        new("D", "Daily(Tuesday - Saturday)"),
        new("W", "Weekly"),
        new("E", "Daily(EveryDay)"),
        new("M", "Monthly"),
    ];

    /// <summary>CLNINVTYPE: the legacy combo stores DISPLAY_MEMBER in rpt_format.</summary>
    public static IReadOnlyList<CodeOption> Formats { get; } =
    [
        new("RTF", "RTF"),
        new("XLS", "XLS"),
        new("PDF", "PDF"),
    ];

    public const string InventoryReportTypeGroup = "RptClInv_RptType";
    public const string InventoryShortageGroup = "RptClInv_Shortage";
    public const string ReceivingReportTypeGroup = "RptClRecv_RptType";
}

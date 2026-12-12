namespace Acuative.InsideEdge.Domain.Setup.AutomatedReports;

public sealed class CcRptOpenLabor : SetupEntity
{
    public int RecordId { get; set; }
    public string ContractCd { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public string ToEmail { get; set; } = string.Empty;
    public string? BccEmail { get; set; }
    public string RptFreq { get; set; } = string.Empty;
    public string RptFormat { get; set; } = string.Empty;
    public byte OutputScheduledEmp { get; set; }
    public string? Comments { get; set; }
    public string? XmlExportPath { get; set; }
}

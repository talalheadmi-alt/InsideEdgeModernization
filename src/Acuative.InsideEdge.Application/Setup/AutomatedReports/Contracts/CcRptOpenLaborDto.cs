namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;

public sealed class CcRptOpenLaborDto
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
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public string? XmlExportPath { get; set; }
}

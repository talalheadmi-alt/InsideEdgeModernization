namespace Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;

public sealed class CcRptProjectStatusDto
{
    public int RecordId { get; set; }
    public string ContractCd { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public string ToEmail { get; set; } = string.Empty;
    public string? BccEmail { get; set; }
    public string RptFreq { get; set; } = string.Empty;
    public string RptFormat { get; set; } = string.Empty;
    public string EmpTypeCd { get; set; } = string.Empty;
    public int? EmpId { get; set; }
    public short ByZone { get; set; }
    public string ByState { get; set; } = string.Empty;
    public byte OutputDetail { get; set; }
    public short? DailyRpt { get; set; }
    public string? Comments { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_chg (legacy table, all columns).</summary>
internal sealed class EmployeeChange
{
    public int EmployeeId { get; set; }
    public DateTime LastChangedDateTime { get; set; }
    public string? OldEmployeeTypeCode { get; set; }
    public string? NewEmployeeTypeCode { get; set; }
    public string? ReasonCode { get; set; }
    public string? ReasonCodeType { get; set; }
    public DateTime? OldHireDate { get; set; }
    public DateTime? NewHireDate { get; set; }
    public DateTime? OldTerminationDate { get; set; }
    public DateTime? NewTerminationDate { get; set; }
    public string? OldConsultantIndicator { get; set; }
    public string? NewConsultantIndicator { get; set; }
    public int? LastChangedBy { get; set; }
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string? Comments { get; set; }
    public string? OldEmployeeEmploymentTypeCode { get; set; }
    public string? NewEmployeeEmploymentTypeCode { get; set; }
    public string? OldActiveIndicator { get; set; }
    public string? NewActiveIndicator { get; set; }
}

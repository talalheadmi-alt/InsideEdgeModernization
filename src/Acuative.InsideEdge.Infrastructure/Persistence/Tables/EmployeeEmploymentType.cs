namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>dbo.emp_employment_type (legacy table, all columns).</summary>
internal sealed class EmployeeEmploymentType
{
    public string EmployeeEmploymentTypeCode { get; set; } = null!;
    public string EmployeeEmploymentTypeDescription { get; set; } = null!;
    public string ActiveIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string ConsultantIndicator { get; set; } = null!;
    public string? EmploymentTypeIndicator { get; set; }
    public string? FfaAccountType { get; set; }
    public string EmploymentType360ValidIndicator { get; set; } = null!;
    public string ValidateOverlapIndicator { get; set; } = null!;
    public string ValidateSkillsIndicator { get; set; } = null!;
    public string ValidatePartsIndicator { get; set; } = null!;
    public string PayrollEmailIndicator { get; set; } = null!;
}

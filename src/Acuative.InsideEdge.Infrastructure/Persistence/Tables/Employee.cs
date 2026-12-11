namespace Acuative.InsideEdge.Infrastructure.Persistence.Tables;

/// <summary>Read-only view of dbo.employee (only the columns the API uses). Passwords change through stored procedures.</summary>
internal sealed class Employee
{
    public int EmployeeId { get; set; }
    public string? LanId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? DepartmentId { get; set; }
    public string? TitleCode { get; set; }
    public string? Email { get; set; }
    public string? Address1 { get; set; }
    public string? Address2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public string? Country { get; set; }
    public string ActiveInd { get; set; } = "Y";
    public string? Comments { get; set; }
    public DateTime? HireDate { get; set; }
    public DateTime? TerminationDate { get; set; }
    public string? OfficeCode { get; set; }
    public int? TruckId { get; set; }
    public string? Company { get; set; }
    public short? Zone { get; set; }
    public string? PayrollIdNumber { get; set; }
    public int? ReportsTo { get; set; }
    public string ConsultantIndicator { get; set; } = null!;
    public string CommissionPayableIndicator { get; set; } = null!;
    public int LastUpdateUserId { get; set; }
    public DateTime LastUpdateDateTime { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public string ShipToHoldLocationIndicator { get; set; } = null!;
    public string Employee360ValidIndicator { get; set; } = null!;
    public string GpsSourceCode { get; set; } = null!;
    public string? EmployeeEmploymentTypeCode { get; set; }
    public short? DispatchZone { get; set; }
    public DateTime CreatedDateTime { get; set; }
    public string? PayrollEmailAddress { get; set; }
}

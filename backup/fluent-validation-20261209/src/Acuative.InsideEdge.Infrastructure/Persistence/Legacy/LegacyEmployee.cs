namespace Acuative.InsideEdge.Infrastructure.Persistence.Legacy;

/// <summary>Read-only view of dbo.employee (only the columns the API uses). Passwords change through stored procedures.</summary>
internal sealed class LegacyEmployee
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
}

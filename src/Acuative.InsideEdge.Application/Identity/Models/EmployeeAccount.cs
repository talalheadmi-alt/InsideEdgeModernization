namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed record EmployeeAccount(
    int EmployeeId,
    string? LanId,
    string FullName,
    string DisplayName,
    string? DepartmentId,
    string? WfmGroupCode,
    string? Email);

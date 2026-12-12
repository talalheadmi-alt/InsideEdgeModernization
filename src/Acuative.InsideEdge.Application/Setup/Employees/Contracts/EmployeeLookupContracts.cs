namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

/// <summary>
/// One match of the legacy "Employee Last Name" search (STR_EMPLASTNAMESEARCH_SQL): the employee with one of its
/// employee types. Used by the employee phone, skill assignment and login activity screens.
/// </summary>
public sealed record EmployeeSearchResult(
    int EmployeeId,
    string LastName,
    string FirstName,
    string? EmployeeTypeDescription,
    string ActiveIndicator,
    string? RegionDescription);

/// <summary>An active employee type (emp_type), the legacy "Emp Type" search combo.</summary>
public sealed record EmployeeTypeOption(string Code, string Description);

/// <summary>An active region (zone table), the legacy "Zone" / "Region" search combo.</summary>
public sealed record RegionOption(int Region, string Description);

/// <summary>An active dispatch zone (dispatch_zone table), the legacy "Zone" search combo of the skill assignment screen.</summary>
public sealed record DispatchZoneOption(int DispatchZone, string Description);

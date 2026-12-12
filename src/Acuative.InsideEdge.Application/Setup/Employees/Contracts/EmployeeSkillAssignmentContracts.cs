namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

/// <summary>An employee skill code (emp_skill_set). Only active codes can be assigned; assigned inactive ones still show.</summary>
public sealed record EmployeeSkillOption(string Code, string Description, string ActiveIndicator);

/// <summary>A proficiency of the legacy "Emp Skill Proficiency" list (BusinessData EMP_SKILL_PROFICIENCY).</summary>
public sealed record SkillProficiencyOption(decimal Value, string Label);

/// <summary>
/// One skill of one employee (legacy SQL_GET_EMP_SKILLS): the employee columns of the legacy grid, the skill and its
/// editable proficiency and dates.
/// </summary>
public sealed record EmployeeSkillAssignmentDto(
    int EmployeeId,
    string EmployeeName,
    string? RegionDescription,
    string? TitleDescription,
    string? EmployeeTypeCode,
    string? City,
    string? State,
    string? Zip,
    string? ConsultantIndicator,
    string? Phone,
    string? PhoneMask,
    string SkillCode,
    string SkillDescription,
    string? SkillActiveIndicator,
    decimal Proficiency,
    string? DispatchZoneDescription,
    DateTime? StartDate,
    DateTime? EndDate,
    int LastUpdateUserId,
    DateTime LastUpdateDate,
    byte[] RowVersion);

/// <summary>An employee that does not have the skill yet (legacy SQL_GET_EMP_WO_SKILL), a candidate of the Add pop-up.</summary>
public sealed record SkillCandidateDto(
    int EmployeeId,
    string EmployeeName,
    string? RegionDescription,
    string? TitleDescription,
    string? EmployeeTypeCode,
    string? City,
    string? State,
    string? Zip,
    string? ConsultantIndicator,
    string? Phone,
    string? PhoneMask,
    string? DispatchZoneDescription);

/// <summary>
/// The legacy search of the skill screens: one employee, or all active employees of a dispatch zone, region and
/// employee type that have (or lack) a skill. Null values do not filter.
/// </summary>
public sealed record EmployeeSkillFilter(int? EmployeeId, int? DispatchZone, int? Region, string? EmployeeTypeCode, string? SkillCode);

/// <summary>What a change does to the assignment of one skill to one employee (the legacy isAdd flags).</summary>
public static class SkillChangeMode
{
    public const string Add = "A";
    public const string Update = "U";
    public const string Delete = "D";
}

/// <summary>One row of the legacy Save: add a skill, change its proficiency and dates, or remove it.</summary>
public sealed class EmployeeSkillChange
{
    /// <summary>"A" (add), "U" (update) or "D" (delete), see <see cref="SkillChangeMode"/>.</summary>
    public string? Mode { get; set; }

    public int EmployeeId { get; set; }

    public string? SkillCode { get; set; }

    public decimal? Proficiency { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    /// <summary>Required for update and delete: the rowVersion read with the assignment.</summary>
    public byte[]? RowVersion { get; set; }
}

/// <summary>All the changes of one Save; they are applied together or not at all (usp_EmpSkillAssign_Save).</summary>
public sealed class SaveEmployeeSkillsRequest
{
    public IReadOnlyList<EmployeeSkillChange>? Changes { get; set; }
}

public sealed record SaveEmployeeSkillsResult(int Added, int Updated, int Deleted);

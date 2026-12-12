namespace Acuative.InsideEdge.Domain.Setup.Employees;

/// <summary>
/// dbo.emp_emp_skill_set: a skill assigned to an employee, with the proficiency and the optional dates it applies
/// (legacy Employee Skill Assignment, usp_EmpSkillAssign_Save).
/// </summary>
public sealed class EmployeeSkillAssignment : SetupEntity
{
    /// <summary>Proficiency of a new assignment (the column default, the legacy pop-up default "1.0").</summary>
    public const decimal DefaultProficiency = 1.0m;

    public string SkillCode { get; set; } = string.Empty;

    public int EmployeeId { get; set; }

    public decimal Proficiency { get; set; } = DefaultProficiency;

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }
}

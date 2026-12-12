using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class CreateEmpSkillSetRequest
{
    [Required, StringLength(3)]
    public string? EmpSkillCd { get; set; }

    [Required, StringLength(35)]
    public string? EmpSkillDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}

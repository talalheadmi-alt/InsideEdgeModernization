using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class CreateDepartmentRequest
{
    [Required, StringLength(6)]
    public string? DeptId { get; set; }

    [Required, StringLength(50)]
    public string? DeptDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}

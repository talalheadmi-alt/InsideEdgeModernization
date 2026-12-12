using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class CreateEmpTitleRequest
{
    [Required, StringLength(5)]
    public string? EmpTitleCd { get; set; }

    [Required, StringLength(50)]
    public string? EmpTitleDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}

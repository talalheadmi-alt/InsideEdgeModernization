using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class CreateEmpPhoneTypeRequest
{
    [Required, StringLength(3)]
    public string? EmpPhoneTypeCd { get; set; }

    [Required, StringLength(20)]
    public string? EmpPhoneTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }
}

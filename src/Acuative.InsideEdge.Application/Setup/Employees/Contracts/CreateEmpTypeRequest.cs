using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class CreateEmpTypeRequest
{
    [Required, StringLength(4)]
    public string? EmpTypeCd { get; set; }

    [Required, StringLength(35)]
    public string? EmpTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(1)]
    public string? ZoneReqInd { get; set; }

    [StringLength(1)]
    public string? DispatchZoneReqInd { get; set; }
}

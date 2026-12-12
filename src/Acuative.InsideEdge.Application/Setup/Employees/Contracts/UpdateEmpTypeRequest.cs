using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Setup.Employees.Contracts;

public sealed class UpdateEmpTypeRequest
{
    [Required, StringLength(35)]
    public string? EmpTypeDesc { get; set; }

    [StringLength(1), RegularExpression("^[YN]$", ErrorMessage = "Use Y or N.")]
    public string? ActiveInd { get; set; }

    [Required, StringLength(1)]
    public string? ZoneReqInd { get; set; }

    [StringLength(1)]
    public string? DispatchZoneReqInd { get; set; }

    [Required]
    public byte[]? RowVersion { get; set; }
}

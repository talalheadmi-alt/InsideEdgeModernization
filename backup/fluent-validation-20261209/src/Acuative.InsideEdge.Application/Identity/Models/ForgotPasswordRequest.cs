using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed class ForgotPasswordRequest
{
    [Range(1, 999_999_999)]
    public int EmployeeId { get; set; }
}

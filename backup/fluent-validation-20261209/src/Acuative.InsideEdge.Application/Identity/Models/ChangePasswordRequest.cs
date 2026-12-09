using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed class ChangePasswordRequest
{
    [Required, StringLength(128)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(PasswordComplexityPolicy.MaxLength, MinimumLength = PasswordComplexityPolicy.MinLength)]
    public string NewPassword { get; set; } = string.Empty;

    [Required, Compare(nameof(NewPassword), ErrorMessage = "The new password and the confirmation do not match.")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

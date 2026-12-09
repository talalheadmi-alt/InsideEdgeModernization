using System.ComponentModel.DataAnnotations;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed class LoginRequest
{
    [EnumDataType(typeof(AuthenticationMode))]
    public AuthenticationMode Mode { get; set; } = AuthenticationMode.InsidEdge;

    [Required, StringLength(100)]
    public string UserName { get; set; } = string.Empty;

    [Required, StringLength(128)]
    public string Password { get; set; } = string.Empty;
}

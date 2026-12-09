using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Identity.Models;

public sealed class RefreshTokenRequest
{
    [Required, StringLength(200)]
    public string RefreshToken { get; set; } = string.Empty;
}

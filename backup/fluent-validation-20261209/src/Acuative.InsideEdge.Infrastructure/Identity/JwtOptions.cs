using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string SectionName = "Authentication:Jwt";

    [Required]
    public string Issuer { get; set; } = "InsideEdge";

    [Required]
    public string Audience { get; set; } = "InsideEdge";

    [Required, MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    [Range(1, 120)]
    public int AccessTokenMinutes { get; set; } = 15;

    [Range(1, 720)]
    public int RefreshTokenHours { get; set; } = 10;
}

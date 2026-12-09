using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Infrastructure.Identity;

public sealed class LegacyPasswordOptions
{
    public const string SectionName = "Authentication:LegacyPassword";

    [Required, MinLength(8)]
    public string Passphrase { get; set; } = string.Empty;

    [Required]
    public string InitializationVector { get; set; } = string.Empty;
}

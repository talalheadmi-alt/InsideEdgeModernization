using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Infrastructure.Identity;

public sealed class ActiveDirectoryOptions
{
    public const string SectionName = "Authentication:ActiveDirectory";

    public bool Enabled { get; set; } = true;

    [Required]
    public string Domain { get; set; } = "telsource.net";

    public string? Server { get; set; }

    [Range(1, 65535)]
    public int Port { get; set; } = 389;

    public bool UseSsl { get; set; }

    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 10;
}

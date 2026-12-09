using System.ComponentModel.DataAnnotations;

namespace Acuative.InsideEdge.Application.Identity;

public sealed class LoginOptions
{
    public const string SectionName = "Authentication:Login";

    [Range(0, 365)]
    public int RegularPasswordPromptDays { get; set; } = 13;

    [Range(0, 365)]
    public int TemporaryPasswordPromptDays { get; set; } = 6;

    public PasswordLifetime ChangedPasswordLifetime { get; set; } = new() { DatePart = "dd", Value = 90 };

    public PasswordLifetime TemporaryPasswordLifetime { get; set; } = new() { DatePart = "hh", Value = 1 };

    [Range(1, 100)]
    public int MaxFailedAttempts { get; set; } = 5;

    [Range(1, 1440)]
    public int LockoutMinutes { get; set; } = 15;
}

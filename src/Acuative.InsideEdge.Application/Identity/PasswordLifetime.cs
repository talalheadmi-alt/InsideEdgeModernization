namespace Acuative.InsideEdge.Application.Identity;

public sealed class PasswordLifetime
{
    public static readonly IReadOnlySet<string> AllowedDateParts =
        new HashSet<string>(["yy", "mm", "ww", "dd", "hh", "mi"], StringComparer.OrdinalIgnoreCase);

    public string DatePart { get; set; } = "dd";

    public int Value { get; set; } = 1;

    public bool IsValid => AllowedDateParts.Contains(DatePart) && Value > 0;
}

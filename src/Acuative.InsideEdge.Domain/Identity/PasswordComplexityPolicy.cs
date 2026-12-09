namespace Acuative.InsideEdge.Domain.Identity;

public static class PasswordComplexityPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 30;

    public const string Description =
        "The password must be 8 to 30 characters and contain at least three of: a digit, an upper-case letter, a lower-case letter, a special character.";

    public static bool IsSatisfiedBy(string? password)
    {
        if (password is null || password.Length is < MinLength or > MaxLength)
        {
            return false;
        }

        var hasDigit = password.Any(char.IsAsciiDigit);
        var hasUpper = password.Any(char.IsAsciiLetterUpper);
        var hasLower = password.Any(char.IsAsciiLetterLower);
        var hasOther = password.Any(c => !char.IsAsciiLetterOrDigit(c));

        // Same four combinations as the legacy regular expression.
        return (hasDigit && hasUpper && hasLower)
            || (hasDigit && hasOther && hasLower)
            || (hasOther && hasUpper && hasLower)
            || (hasDigit && hasUpper && hasOther);
    }
}

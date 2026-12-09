using System.Text.RegularExpressions;
using Acuative.InsideEdge.Application.Common.Resources;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

/// <summary>
/// Phone number rules of the legacy employee screens: the input mask of the employee country (country.phone_mask, a
/// .NET MaskedTextBox mask) and the digits-only storage of United States, Canada and US territory numbers
/// (CommonUtility.NormalizePhoneNumber).
/// </summary>
public static partial class PhoneNumberRules
{
    /// <summary>The message of a missing or too long text field (the FluentValidation texts of ErrorMessages).</summary>
    internal static string Required(string label) => ErrorMessages.NotEmptyValidator.Replace("{PropertyName}", label, StringComparison.Ordinal);

    internal static string TooLong(int maxLength) => ErrorMessages.MaximumLengthValidator.Replace("{MaxLength}", maxLength.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);

    /// <summary>The country is "US" or "CA", or the country is marked as a US territory.</summary>
    public static bool IsNorthAmerican(string? country, string? usTerritoryIndicator) =>
        string.Equals(country?.Trim(), "US", StringComparison.OrdinalIgnoreCase)
        || string.Equals(country?.Trim(), "CA", StringComparison.OrdinalIgnoreCase)
        || string.Equals(usTerritoryIndicator?.Trim(), "Y", StringComparison.OrdinalIgnoreCase);

    /// <summary>Digits only for North America (the masked editor commits the separators too), otherwise trimmed as entered.</summary>
    public static string Normalize(string? number, string? country, string? usTerritoryIndicator)
    {
        var text = (number ?? string.Empty).Trim();
        return IsNorthAmerican(country, usTerritoryIndicator) ? NonDigits().Replace(text, string.Empty) : text;
    }

    /// <summary>
    /// True when the number fills the mask: "0" a required digit, "9" an optional digit, "#" optional digit or space,
    /// "L" a required and "?" an optional letter, "A" a required and "a" an optional letter or digit, "&amp;" a required and
    /// "C" an optional character. Other characters of the mask are separators; the number may contain them or not.
    /// A blank mask accepts any number.
    /// </summary>
    public static bool MatchesMask(string? number, string? mask)
    {
        if (string.IsNullOrWhiteSpace(mask))
        {
            return true;
        }

        var placeholders = mask.Where(c => "09#L?AaC&".Contains(c, StringComparison.Ordinal)).ToList();
        if (placeholders.Count == 0)
        {
            return true;
        }

        var characters = (number ?? string.Empty).Where(char.IsLetterOrDigit).ToList();
        var position = 0;
        foreach (var placeholder in placeholders)
        {
            var optional = placeholder is '9' or '#' or '?' or 'a' or 'C';
            if (position < characters.Count && Accepts(placeholder, characters[position]))
            {
                position++;
            }
            else if (!optional)
            {
                return false;
            }
        }

        return position == characters.Count;
    }

    private static bool Accepts(char placeholder, char value) => placeholder switch
    {
        '0' or '9' or '#' => char.IsDigit(value),
        'L' or '?' => char.IsLetter(value),
        'A' or 'a' => char.IsLetterOrDigit(value),
        _ => true
    };

    [GeneratedRegex("[^0-9]")]
    private static partial Regex NonDigits();
}

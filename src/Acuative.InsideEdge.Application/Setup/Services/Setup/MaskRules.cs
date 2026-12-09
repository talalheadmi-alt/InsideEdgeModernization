namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

/// <summary>
/// The legacy .NET MaskedTextBox masks of the country table (zip_mask, phone_mask). The masked text boxes of the Vendor
/// screen do not store the literal characters of the mask: "(949) 555-1234" is saved as 9495551234.
/// </summary>
public static class MaskRules
{
    private const string Placeholders = "09#L?AaC&";
    private const string DigitPlaceholders = "09#";

    /// <summary>True when the value fills the mask (see <see cref="PhoneNumberRules.MatchesMask"/>). A blank mask accepts any value.</summary>
    public static bool Matches(string? value, string? mask) => PhoneNumberRules.MatchesMask(value, mask);

    /// <summary>The value without the literal characters of the mask ("12345-6789" with "00000-9999" gives "123456789").</summary>
    public static string? RemoveLiterals(string? value, string? mask)
    {
        if (value is null || string.IsNullOrWhiteSpace(mask))
        {
            return value;
        }

        var literals = Literals(mask);
        return literals.Count == 0 ? value : new string(value.Where(c => !literals.Contains(c)).ToArray());
    }

    /// <summary>
    /// A phone number as the legacy masked box stores it: the literals removed and, for masks of digit placeholders only
    /// (all masks in the country table), digits only.
    /// </summary>
    public static string? NormalizePhone(string? value, string? mask)
    {
        var text = RemoveLiterals(value, mask)?.Trim();
        if (string.IsNullOrEmpty(text) || string.IsNullOrWhiteSpace(mask))
        {
            return string.IsNullOrEmpty(text) ? null : text;
        }

        var digitsOnly = mask.Where(c => Placeholders.Contains(c, StringComparison.Ordinal)).All(c => DigitPlaceholders.Contains(c, StringComparison.Ordinal));
        return digitsOnly ? new string(text.Where(char.IsDigit).ToArray()) : text;
    }

    private static HashSet<char> Literals(string mask)
    {
        var literals = new HashSet<char>();
        for (var i = 0; i < mask.Length; i++)
        {
            var c = mask[i];
            if (c == '\\' && i + 1 < mask.Length)
            {
                literals.Add(mask[++i]);
            }
            else if (!Placeholders.Contains(c, StringComparison.Ordinal) && c is not '<' and not '>' and not '|')
            {
                literals.Add(c);
            }
        }

        return literals;
    }
}

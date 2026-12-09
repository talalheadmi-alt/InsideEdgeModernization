using System.Globalization;

namespace Acuative.InsideEdge.Application.Common.Validation;

/// <summary>The SQL decimal(precision, scale) digit rule shared by DecimalPrecisionAttribute and DecimalPrecisionValidator.</summary>
public static class DecimalDigits
{
    /// <summary>
    /// True when the value has at most precision - scale digits before and scale digits after the decimal point.
    /// Leading zeros before the point and trailing zeros after it do not count; the sign is ignored.
    /// </summary>
    public static bool Fits(decimal value, int precision, int scale)
    {
        var text = Math.Abs(value).ToString(CultureInfo.InvariantCulture);
        var separator = text.IndexOf('.', StringComparison.Ordinal);
        var integerPart = separator < 0 ? text : text[..separator];
        var fractionPart = separator < 0 ? string.Empty : text[(separator + 1)..].TrimEnd('0');
        var integerDigits = integerPart.TrimStart('0').Length;

        return integerDigits <= precision - scale && fractionPart.Length <= scale;
    }
}

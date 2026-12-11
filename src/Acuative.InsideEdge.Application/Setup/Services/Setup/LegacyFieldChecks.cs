using System.Globalization;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Common.Validation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

/// <summary>Per-column checks of the legacy generic grid (GenericMaintanceForm CellEndEdit and validations) shared by setup services.</summary>
internal static class LegacyFieldChecks
{
    private static readonly string[] TimeFormats = ["HH:mm:ss", "H:mm:ss", "HH:mm"];

    /// <summary>5020: a value that is not a time of day (mask ##:##:##).</summary>
    public static void Time(FieldErrors errors, string field, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value)
            && !DateTime.TryParseExact(value.Trim(), TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            errors.Add(field, ErrorMessages.InvalidTime);
        }
    }

    /// <summary>5017: an end date before the start date.</summary>
    public static void EndNotBeforeStart(FieldErrors errors, string field, DateTime? start, DateTime? end)
    {
        if (start is { } from && end is { } to && to.Date < from.Date)
        {
            errors.Add(field, ErrorMessages.EndDateBeforeStartDate);
        }
    }

    /// <summary>Numeric text columns keep digits only.</summary>
    public static void Digits(FieldErrors errors, string field, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && !value.Trim().All(char.IsAsciiDigit))
        {
            errors.Add(field, ErrorMessages.DigitsOnly);
        }
    }

    /// <summary>8014: a filled web address must be an http(s) URL (a missing scheme is read as http, as the legacy check did).</summary>
    public static void WebAddress(FieldErrors errors, string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var text = value.Trim();
        var candidate = text.Contains("://", StringComparison.Ordinal) ? text : "http://" + text;
        if (text.Contains(' ', StringComparison.Ordinal)
            || !Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https")
            || !uri.Host.Contains('.', StringComparison.Ordinal))
        {
            errors.Add(field, ErrorMessages.InvalidWebAddress);
        }
    }
}

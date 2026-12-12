using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Acuative.InsideEdge.Integrations.Common;

/// <summary>Lenient JSON reading of carrier replies: camelCase names, and values that are a number or a string.</summary>
internal static class CarrierJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public static int? ToInt(JsonElement? value) => value switch
    {
        { ValueKind: JsonValueKind.Number } number when number.TryGetInt32(out var count) => count,
        { ValueKind: JsonValueKind.String } text when int.TryParse(text.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) => count,
        _ => null,
    };

    /// <summary>An ISO 8601 timestamp, keeping its offset.</summary>
    public static DateTimeOffset? ToTimestamp(string? value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp) ? timestamp : null;

    /// <summary>A yyyyMMdd date and optional HHmmss time as a clock time (offset zero).</summary>
    public static DateTimeOffset? ToClockTime(string? date, string? time = null)
    {
        if (!DateTime.TryParseExact(date, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            return null;
        }

        var clock = (time ?? string.Empty).Trim().PadLeft(6, '0');
        if (clock.Length == 6
            && int.TryParse(clock.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var hours) && hours < 24
            && int.TryParse(clock.AsSpan(2, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) && minutes < 60
            && int.TryParse(clock.AsSpan(4, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds < 60)
        {
            day = day.Add(new TimeSpan(hours, minutes, seconds));
        }

        return new DateTimeOffset(day, TimeSpan.Zero);
    }

    /// <summary>The first non-blank value.</summary>
    public static string? FirstText(params string?[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();
}

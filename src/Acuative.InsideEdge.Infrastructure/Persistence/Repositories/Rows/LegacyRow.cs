using System.Globalization;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;

/// <summary>
/// Reads the columns of a Dapper row of a legacy procedure by their legacy names (a procedure's columns cannot be
/// aliased). A missing column or NULL reads as the default; text is trimmed at the end (char columns are padded).
/// </summary>
internal static class LegacyRow
{
    public static IDictionary<string, object> Of(object row) => (IDictionary<string, object>)row;

    public static decimal Decimal(IDictionary<string, object> row, string column) =>
        Value(row, column) is { } value ? Convert.ToDecimal(value, CultureInfo.InvariantCulture) : 0m;

    public static int Int(IDictionary<string, object> row, string column) => IntOrNull(row, column) ?? 0;

    public static int? IntOrNull(IDictionary<string, object> row, string column) =>
        Value(row, column) is { } value ? Convert.ToInt32(value, CultureInfo.InvariantCulture) : null;

    public static string? Text(IDictionary<string, object> row, string column) =>
        Value(row, column) is { } value ? Convert.ToString(value, CultureInfo.InvariantCulture)?.TrimEnd() : null;

    public static DateTime? Date(IDictionary<string, object> row, string column) =>
        Value(row, column) is DateTime value && value != DateTime.MinValue ? value : null;

    private static object? Value(IDictionary<string, object> row, string column) =>
        row.TryGetValue(column, out var value) && value is not null && value is not DBNull ? value : null;
}

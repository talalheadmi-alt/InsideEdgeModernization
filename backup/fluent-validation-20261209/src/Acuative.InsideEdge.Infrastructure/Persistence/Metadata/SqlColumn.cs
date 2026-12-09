using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Metadata;

internal sealed record SqlColumn(
    string PropertyName,
    string ColumnName,
    Type ClrType,
    bool IsKey,
    bool IsFixedLengthString,
    bool IsUnicode,
    string StoreType)
{
    public string QuotedName { get; } = Quote(ColumnName);

    public bool IsString => ClrType == typeof(string);

    public bool IsSortable => StoreType is not ("text" or "ntext" or "image") && ClrType != typeof(byte[]);

    public string SelectExpression => IsFixedLengthString
        ? $"RTRIM({QuotedName}) AS {Quote(PropertyName)}"
        : $"{QuotedName} AS {Quote(PropertyName)}";

    public object? ToParameter(object? value) => value is string text
        ? new DbString { Value = text, IsAnsi = !IsUnicode }
        : value;

    public static string Quote(string identifier) => "[" + identifier.Replace("]", "]]", StringComparison.Ordinal) + "]";
}

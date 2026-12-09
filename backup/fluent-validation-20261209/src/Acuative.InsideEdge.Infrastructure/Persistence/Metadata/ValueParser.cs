using System.Globalization;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Metadata;

internal static class ValueParser
{
    public static bool TryParse(string? text, Type targetType, out object? value)
    {
        value = null;
        var type = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (text is null)
        {
            return !targetType.IsValueType || Nullable.GetUnderlyingType(targetType) is not null;
        }

        var trimmed = text.Trim();
        if (type == typeof(string))
        {
            value = trimmed;
            return true;
        }

        if (trimmed.Length == 0)
        {
            return false;
        }

        var culture = CultureInfo.InvariantCulture;
        value = Type.GetTypeCode(type) switch
        {
            TypeCode.Byte when byte.TryParse(trimmed, NumberStyles.Integer, culture, out var v) => v,
            TypeCode.Int16 when short.TryParse(trimmed, NumberStyles.Integer, culture, out var v) => v,
            TypeCode.Int32 when int.TryParse(trimmed, NumberStyles.Integer, culture, out var v) => v,
            TypeCode.Int64 when long.TryParse(trimmed, NumberStyles.Integer, culture, out var v) => v,
            TypeCode.Decimal when decimal.TryParse(trimmed, NumberStyles.Number, culture, out var v) => v,
            TypeCode.Double when double.TryParse(trimmed, NumberStyles.Float, culture, out var v) => v,
            TypeCode.Single when float.TryParse(trimmed, NumberStyles.Float, culture, out var v) => v,
            TypeCode.Boolean when bool.TryParse(trimmed, out var v) => v,
            TypeCode.DateTime when DateTime.TryParse(trimmed, culture, DateTimeStyles.None, out var v) => v,
            _ when type == typeof(Guid) && Guid.TryParse(trimmed, out var v) => v,
            _ => null
        };

        return value is not null;
    }
}

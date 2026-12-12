using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using Acuative.InsideEdge.Application.Common.Resources;
using Acuative.InsideEdge.Application.Setup.Administration.Persistence;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Lookups;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Application.Setup.Metadata;

/// <summary>
/// Rules of the legacy generic maintenance grid (GenericMaintanceForm) that the generated validators do not hold,
/// applied by the setup services: columns the screen requires, combo values that must come from their BusinessData list,
/// the case of typed text and check boxes that always store Y or N. The facts are in <see cref="SetupFieldOverrides"/>
/// and <see cref="SetupLookups.ListFields"/>.
/// </summary>
public static class LegacyGridRules
{
    private static readonly ConcurrentDictionary<Type, string?> Routes = new();

    /// <summary>The setup route of an entity, or null when it is not a setup table.</summary>
    public static string? RouteOf(Type entityType) =>
        Routes.GetOrAdd(entityType, type => SetupCatalog.Tables.FirstOrDefault(t => t.EntityType == type)?.Route);

    /// <summary>
    /// Message 5000 (mandatory field) for the columns in <see cref="SetupFieldOverrides.Required"/> that are empty, and the
    /// legacy numeric limits (<see cref="SetupFieldOverrides.Ranges"/>) and text limits (<see cref="SetupFieldOverrides.MaxLengths"/>).
    /// </summary>
    public static Error? CheckColumns(string route, object request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var property in ReadableProperties(request.GetType()))
        {
            var value = property.GetValue(request);
            if (SetupFieldOverrides.IsRequired(route, property.Name) && IsEmpty(value))
            {
                errors[property.Name] = [Format(ErrorMessages.NotEmptyValidator, route, property)];
            }
            else if (SetupFieldOverrides.RangeFor(route, property.Name) is { } range && Number(value) is { } number
                && (number < range.Min || number > range.Max))
            {
                errors[property.Name] = [range.Max is { } max
                    ? string.Format(CultureInfo.InvariantCulture, ErrorMessages.NumberOutOfRange, range.Min, max)
                    : ErrorMessages.NumberNotNegative];
            }
            else if (SetupLookups.FixedFor(route, property.Name) is { } list && !list.Allows(Text(value)))
            {
                errors[property.Name] = [Format(ErrorMessages.ValueNotInList, route, property)];
            }
            else if (SetupFieldOverrides.MaxLengthFor(route, property.Name) is { } maxLength && value is string { } text && text.Trim().Length > maxLength)
            {
                errors[property.Name] = [ErrorMessages.MaximumLengthValidator.Replace("{MaxLength}", maxLength.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)];
            }
        }

        return errors.Count == 0 ? null : Error.Validation("validation.failed", ErrorMessages.ValidationFailed, errors);
    }

    /// <summary>A combo value that is not in its BusinessData list (legacy combos only offer the listed values).</summary>
    public static async Task<Error?> CheckListsAsync(IBusinessDataStore store, string route, object request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(request);

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var property in ReadableProperties(request.GetType()))
        {
            if (SetupLookups.ListFor(route, property.Name) is { } list
                && !await BusinessDataLists.AllowsAsync(store, list, Text(property.GetValue(request)), ct))
            {
                errors[property.Name] = [Format(ErrorMessages.ValueNotInList, route, property)];
            }
        }

        return errors.Count == 0 ? null : Error.Validation("validation.failed", ErrorMessages.ValidationFailed, errors);
    }

    /// <summary>The text columns of an entity before an update, to tell typed values from untouched ones.</summary>
    public static IReadOnlyDictionary<string, string?> Snapshot(object entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return TextProperties(entity.GetType()).ToDictionary(p => p.Name, p => (string?)p.GetValue(entity), StringComparer.Ordinal);
    }

    /// <summary>
    /// Stores typed text the way the legacy grid did: upper case unless the column is an exception (GMF:676-712). Only new
    /// or changed values are converted (the grid converted the cells the user typed in, not the untouched ones). A visible
    /// check box that is empty stores "N" (the grid always wrote Y or N).
    /// </summary>
    /// <param name="before">The values before the update (<see cref="Snapshot"/>), or null for a new row.</param>
    public static void Normalize(string route, object entity, IReadOnlyDictionary<string, string?>? before)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (!SetupFieldOverrides.UpperCaseRoutes.Contains(route))
        {
            return;
        }

        foreach (var property in TextProperties(entity.GetType()))
        {
            var value = (string?)property.GetValue(entity);
            if (SetupFieldOverrides.IsFlag(route, property.Name))
            {
                if (string.IsNullOrWhiteSpace(value) && !SetupFieldOverrides.IsHidden(route, property.Name))
                {
                    property.SetValue(entity, "N");
                }
                else if (value is not null)
                {
                    property.SetValue(entity, value.ToUpperInvariant());
                }

                continue;
            }

            if (value is null || (before is not null && before.TryGetValue(property.Name, out var old) && string.Equals(old, value, StringComparison.Ordinal)))
            {
                continue;
            }

            var converted = SetupFieldOverrides.TextCaseFor(route, property.Name) switch
            {
                TextCase.Upper => value.ToUpperInvariant(),
                TextCase.Lower => value.ToLowerInvariant(),
                _ => value
            };
            if (!string.Equals(converted, value, StringComparison.Ordinal))
            {
                property.SetValue(entity, converted);
            }
        }
    }

    private static string Format(string template, string route, PropertyInfo property) =>
        template.Replace("{PropertyName}", SetupLabels.For(route, property.Name, property.PropertyType), StringComparison.Ordinal);

    private static decimal? Number(object? value) => value switch
    {
        byte b => b,
        short i16 => i16,
        int i32 => i32,
        long i64 => i64,
        decimal d => d,
        _ => null
    };

    private static bool IsEmpty(object? value) => value is null || (value is string text && string.IsNullOrWhiteSpace(text));

    private static string? Text(object? value) => value switch
    {
        null => null,
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString()
    };

    private static IEnumerable<PropertyInfo> ReadableProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead && p.GetIndexParameters().Length == 0);

    private static IEnumerable<PropertyInfo> TextProperties(Type type) =>
        ReadableProperties(type).Where(p => p.CanWrite && p.PropertyType == typeof(string));
}

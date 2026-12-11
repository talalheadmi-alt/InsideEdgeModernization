using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Acuative.InsideEdge.Application.Common.Validation;
using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Application.Setup.Lookups;
using Acuative.InsideEdge.Application.Setup.Metadata;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Metadata;

/// <summary>
/// Builds setup table schemas from the EF Core model (store types, keys, identity and computed columns) and the
/// generated request DTOs (editable fields and their validation attributes). Each schema is built once.
/// </summary>
public sealed class SetupSchemaProvider(AppDbContext context) : ISetupSchemaProvider
{
    public const int MaxListFields = 8;

    private const string RowVersionProperty = nameof(IRowVersioned.RowVersion);
    private static readonly HashSet<string> AuditProperties = new(StringComparer.OrdinalIgnoreCase) { "LastUpdateUserId", "LastUpdateDt" };
    private static readonly ConcurrentDictionary<Type, SetupTableSchema> Cache = new();

    public SetupTableSchema GetSchema(SetupTableDefinition table)
    {
        ArgumentNullException.ThrowIfNull(table);
        return Cache.GetOrAdd(table.EntityType, _ => Build(context.Model, table));
    }

    internal static SetupTableSchema Build(IModel model, SetupTableDefinition table)
    {
        var entityType = model.FindEntityType(table.EntityType)
            ?? throw new InvalidOperationException($"{table.EntityType.Name} is not mapped in the EF Core model.");
        var keyNames = entityType.FindPrimaryKey()?.Properties.Select(p => p.Name).ToList() ?? [];
        var defaults = Activator.CreateInstance(table.EntityType);

        var fields = new List<FieldDraft>();
        foreach (var dtoProperty in table.DtoType.GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(p => p.MetadataToken))
        {
            // [NotMapped] DTO properties are display values a custom read repository fills (for example EmployeeName).
            if (dtoProperty.Name == RowVersionProperty || dtoProperty.GetCustomAttribute<NotMappedAttribute>() is not null)
            {
                continue;
            }

            var property = entityType.FindProperty(dtoProperty.Name)
                ?? throw new InvalidOperationException($"{table.DtoType.Name}.{dtoProperty.Name} is not mapped on {table.EntityType.Name}.");
            fields.Add(Describe(table, property, keyNames, defaults));
        }

        var ordered = Order(fields, keyNames);
        MarkListFields(ordered);

        var keys = keyNames.Select(ToCamel).ToList();
        return new SetupTableSchema(
            table.Route,
            table.Title,
            PermissionLevel.None,
            CanCreate: false,
            CanEdit: false,
            CanDelete: false,
            table.DeleteMode,
            typeof(IHasActiveFlag).IsAssignableFrom(table.EntityType),
            keys,
            keys.FirstOrDefault() ?? string.Empty,
            ordered.Select(f => f.ToSchema()).ToList());
    }

    private static FieldDraft Describe(SetupTableDefinition table, IProperty property, List<string> keyNames, object? defaults)
    {
        var name = property.Name;
        var clr = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
        var storeType = (property.GetColumnType() ?? string.Empty).ToLowerInvariant();
        var createProperty = table.CreateRequestType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        var updateProperty = table.UpdateRequestType.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        var annotated = createProperty ?? updateProperty;

        var keyIndex = keyNames.IndexOf(name);
        var isKey = keyIndex >= 0;
        var isAudit = AuditProperties.Contains(name);
        var editableOnCreate = createProperty is not null;
        var editableOnUpdate = updateProperty is not null;
        var isFlag = clr == typeof(string) && SetupFieldOverrides.IsFlag(table.Route, name);
        var stringLength = annotated?.GetCustomAttribute<StringLengthAttribute>()?.MaximumLength;
        var precisionAttribute = annotated?.GetCustomAttribute<DecimalPrecisionAttribute>();

        var draft = new FieldDraft
        {
            PropertyName = name,
            Name = ToCamel(name),
            Label = SetupLabels.For(table.Route, name, property.ClrType),
            Required = annotated?.GetCustomAttribute<RequiredAttribute>() is not null || SetupFieldOverrides.IsRequired(table.Route, name),
            Hidden = SetupFieldOverrides.IsHidden(table.Route, name),
            IsKey = isKey,
            KeyOrder = isKey ? keyIndex + 1 : null,
            IsGenerated = isKey && !editableOnCreate,
            EditableOnCreate = editableOnCreate,
            EditableOnUpdate = editableOnUpdate,
            ReadOnly = !editableOnCreate && !editableOnUpdate,
            IsAudit = isAudit,
            Sortable = storeType is not ("text" or "ntext" or "image") && clr != typeof(byte[]),
            LookupRoute = SetupLookups.RouteFor(table.Route, name)
        };

        if (isFlag)
        {
            draft.Type = SetupFieldTypes.Flag;
            draft.MaxLength = 1;
        }
        else if (clr == typeof(bool))
        {
            draft.Type = SetupFieldTypes.Boolean;
        }
        else if (clr == typeof(byte) || clr == typeof(short) || clr == typeof(int) || clr == typeof(long))
        {
            draft.Type = SetupFieldTypes.Integer;
            (draft.Min, draft.Max) = IntegerRange(clr);
        }
        else if (clr == typeof(decimal) || clr == typeof(double) || clr == typeof(float))
        {
            draft.Type = SetupFieldTypes.Decimal;
            draft.Precision = precisionAttribute?.Precision ?? property.GetPrecision();
            draft.Scale = precisionAttribute?.Scale ?? property.GetScale() ?? (draft.Precision is null ? null : 0);
            if (draft.Precision is { } precision && draft.Scale is { } scale)
            {
                var max = Pow10(precision - scale) - Pow10(-scale);
                (draft.Min, draft.Max) = (-max, max);
            }
        }
        else if (clr == typeof(DateTime) || clr == typeof(DateTimeOffset))
        {
            var dateOnly = storeType is "smalldatetime" or "date";
            draft.Type = dateOnly && !isAudit ? SetupFieldTypes.Date : SetupFieldTypes.DateTime;
            (draft.MinDate, draft.MaxDate) = storeType switch
            {
                "smalldatetime" => ("1900-01-01", "2079-06-06"),
                "datetime" => ("1753-01-01", "9999-12-31"),
                _ => ("0001-01-01", "9999-12-31")
            };
        }
        else
        {
            draft.Type = SetupFieldTypes.String;
            draft.MaxLength = stringLength ?? property.GetMaxLength();
            draft.Multiline = draft.MaxLength > 255 || storeType.Contains("(max)", StringComparison.Ordinal) || storeType is "text" or "ntext";
        }

        if (SetupFieldOverrides.RangeFor(table.Route, name) is { } range)
        {
            draft.Min = range.Min;
            draft.Max = range.Max ?? draft.Max;
        }

        if (SetupFieldOverrides.MaxLengthFor(table.Route, name) is { } maxLength)
        {
            draft.MaxLength = maxLength;
        }

        if (editableOnCreate && SetupFieldOverrides.DefaultFor(table.Route, name) is { } legacyDefault)
        {
            draft.DefaultValue = legacyDefault;
        }
        else if (editableOnCreate && defaults is not null && clr == typeof(string)
            && table.EntityType.GetProperty(name)?.GetValue(defaults) is string { Length: > 0 } defaultValue)
        {
            draft.DefaultValue = defaultValue;
        }

        return draft;
    }

    /// <summary>Keys first (key order), then the description/name column, then the other fields, then the active flag, then audit fields.</summary>
    private static List<FieldDraft> Order(List<FieldDraft> fields, List<string> keyNames)
    {
        var keys = keyNames.Select(k => fields.Single(f => f.PropertyName == k));
        var label = LabelField(fields);
        var rest = fields.Where(f => !f.IsKey && f != label && !f.IsAudit && f.PropertyName != SetupFieldOverrides.ActiveFlag);
        var active = fields.Where(f => f.PropertyName == SetupFieldOverrides.ActiveFlag);
        var audit = fields.Where(f => f.IsAudit);

        return keys
            .Concat(label is null ? [] : [label])
            .Concat(rest)
            .Concat(active)
            .Concat(audit)
            .ToList();
    }

    private static FieldDraft? LabelField(List<FieldDraft> fields) =>
        fields.FirstOrDefault(f => !f.IsKey && !f.Multiline && f.Type == SetupFieldTypes.String && f.PropertyName.EndsWith("Desc", StringComparison.Ordinal))
        ?? fields.FirstOrDefault(f => !f.IsKey && !f.Multiline && f.Type == SetupFieldTypes.String && f.PropertyName.EndsWith("Name", StringComparison.Ordinal));

    private static void MarkListFields(List<FieldDraft> ordered)
    {
        var active = ordered.FirstOrDefault(f => f.PropertyName == SetupFieldOverrides.ActiveFlag);
        var budget = active is null ? MaxListFields : MaxListFields - 1;
        var shown = 0;
        foreach (var field in ordered)
        {
            if (field == active || field.IsAudit || field.Hidden || field.Multiline || shown >= budget)
            {
                continue;
            }

            field.ShowInList = true;
            shown++;
        }

        if (active is { Hidden: false })
        {
            active.ShowInList = true;
        }
    }

    private static (decimal Min, decimal Max) IntegerRange(Type clr) =>
        clr == typeof(byte) ? (byte.MinValue, byte.MaxValue)
        : clr == typeof(short) ? (short.MinValue, short.MaxValue)
        : clr == typeof(int) ? (int.MinValue, int.MaxValue)
        : (long.MinValue, long.MaxValue);

    private static decimal Pow10(int exponent) => decimal.Parse("1e" + exponent.ToString(CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);

    private static string ToCamel(string name) => JsonNamingPolicy.CamelCase.ConvertName(name);

    private sealed class FieldDraft
    {
        public required string PropertyName { get; init; }
        public required string Name { get; init; }
        public required string Label { get; init; }
        public string Type { get; set; } = SetupFieldTypes.String;
        public int? MaxLength { get; set; }
        public bool Required { get; init; }
        public bool IsKey { get; init; }
        public int? KeyOrder { get; init; }
        public bool IsGenerated { get; init; }
        public bool EditableOnCreate { get; init; }
        public bool EditableOnUpdate { get; init; }
        public bool ReadOnly { get; init; }
        public bool IsAudit { get; init; }
        public bool ShowInList { get; set; }
        public bool Sortable { get; init; }
        public bool Multiline { get; set; }
        public decimal? Min { get; set; }
        public decimal? Max { get; set; }
        public string? MinDate { get; set; }
        public string? MaxDate { get; set; }
        public int? Precision { get; set; }
        public int? Scale { get; set; }
        public string? DefaultValue { get; set; }
        public string? LookupRoute { get; init; }
        public bool Hidden { get; init; }

        public SetupFieldSchema ToSchema() => new(
            Name, Label, Type, MaxLength, Required, IsKey, KeyOrder, IsGenerated, EditableOnCreate, EditableOnUpdate,
            ReadOnly, IsAudit, ShowInList, Sortable, Multiline, Min, Max, MinDate, MaxDate, Precision, Scale, DefaultValue,
            LookupRoute is null ? null : new SetupLookup(LookupRoute), Hidden);
    }
}

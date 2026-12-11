using Acuative.InsideEdge.Application.Setup.Catalog;
using Acuative.InsideEdge.Domain.Identity;

namespace Acuative.InsideEdge.Application.Setup.Metadata;

/// <summary>Field types understood by the portal's generic forms.</summary>
public static class SetupFieldTypes
{
    public const string String = "string";
    public const string Integer = "integer";
    public const string Decimal = "decimal";
    public const string Boolean = "boolean";

    /// <summary>A char(1) column holding 'Y' or 'N'.</summary>
    public const string Flag = "flag";

    public const string Date = "date";
    public const string DateTime = "dateTime";
}

/// <summary>A dropdown source: another setup table, read through /api/setup/lookups/{Route}.</summary>
public sealed record SetupLookup(string Route);

/// <summary>One field of a setup table, as the portal renders it.</summary>
/// <param name="Name">camelCase JSON property name.</param>
/// <param name="IsGenerated">Key created by the database (identity); hidden on create.</param>
/// <param name="ReadOnly">Never editable (audit, computed and generated columns).</param>
public sealed record SetupFieldSchema(
    string Name,
    string Label,
    string Type,
    int? MaxLength,
    bool Required,
    bool IsKey,
    int? KeyOrder,
    bool IsGenerated,
    bool EditableOnCreate,
    bool EditableOnUpdate,
    bool ReadOnly,
    bool IsAudit,
    bool ShowInList,
    bool Sortable,
    bool Multiline,
    decimal? Min,
    decimal? Max,
    string? MinDate,
    string? MaxDate,
    int? Precision,
    int? Scale,
    string? DefaultValue,
    SetupLookup? Lookup,
    bool Hidden = false);

/// <summary>A setup table with its fields and what the signed-in user may do with it.</summary>
public sealed record SetupTableSchema(
    string Route,
    string Title,
    PermissionLevel Permission,
    bool CanCreate,
    bool CanEdit,
    bool CanDelete,
    SetupDeleteMode DeleteMode,
    bool HasActiveFlag,
    IReadOnlyList<string> Keys,
    string DefaultSort,
    IReadOnlyList<SetupFieldSchema> Fields);

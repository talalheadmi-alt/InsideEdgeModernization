using System.Collections.Concurrent;
using System.Reflection;
using Acuative.InsideEdge.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Metadata;

internal sealed class SqlTableMap
{
    private static readonly ConcurrentDictionary<Type, SqlTableMap> Cache = new();

    private readonly ConcurrentDictionary<Type, string> _selectLists = new();
    private readonly Dictionary<string, SqlColumn> _byProperty;

    private SqlTableMap(string quotedTable, IReadOnlyList<SqlColumn> columns, IReadOnlyList<SqlColumn> keyColumns)
    {
        QuotedTable = quotedTable;
        Columns = columns;
        KeyColumns = keyColumns;
        ActiveColumn = columns.FirstOrDefault(c => c.PropertyName == nameof(IHasActiveFlag.ActiveInd));
        _byProperty = columns.ToDictionary(c => c.PropertyName, StringComparer.OrdinalIgnoreCase);
    }

    public string QuotedTable { get; }

    public IReadOnlyList<SqlColumn> Columns { get; }

    public IReadOnlyList<SqlColumn> KeyColumns { get; }

    public SqlColumn? ActiveColumn { get; }

    public static SqlTableMap For(IModel model, Type entityType) => Cache.GetOrAdd(entityType, type => Build(model, type));

    public SqlColumn? FindByProperty(string propertyName) => _byProperty.GetValueOrDefault(propertyName);

    public string SelectListFor(Type dtoType) => _selectLists.GetOrAdd(dtoType, type =>
    {
        var selected = Columns
            .Where(c => type.GetProperty(c.PropertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase) is { CanWrite: true })
            .Select(c => c.SelectExpression)
            .ToList();

        return selected.Count > 0
            ? string.Join(", ", selected)
            : throw new InvalidOperationException($"{type.Name} has no property matching a column of {QuotedTable}.");
    });

    private static SqlTableMap Build(IModel model, Type type)
    {
        var entityType = model.FindEntityType(type)
            ?? throw new InvalidOperationException($"{type.Name} is not mapped in the EF Core model.");
        var table = entityType.GetTableName()
            ?? throw new InvalidOperationException($"{type.Name} is not mapped to a table.");
        var schema = entityType.GetSchema() ?? AppDbContext.LegacySchema;
        var store = StoreObjectIdentifier.Table(table, schema);
        var keyNames = entityType.FindPrimaryKey()?.Properties.Select(p => p.Name).ToList() ?? [];

        var columns = entityType.GetProperties()
            .Where(p => p.PropertyInfo is not null)
            .Select(p => new SqlColumn(
                p.Name,
                p.GetColumnName(store) ?? p.GetColumnName(),
                Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType,
                keyNames.Contains(p.Name),
                p.ClrType == typeof(string) && p.IsFixedLength() == true,
                p.IsUnicode() ?? true,
                (p.GetColumnType() ?? string.Empty).ToLowerInvariant()))
            .ToList();

        var keyColumns = keyNames.Select(name => columns.Single(c => c.PropertyName == name)).ToList();
        return new SqlTableMap($"{SqlColumn.Quote(schema)}.{SqlColumn.Quote(table)}", columns, keyColumns);
    }
}

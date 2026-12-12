using System.Data;
using System.Text;
using System.Text.RegularExpressions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Dapper;

namespace Acuative.InsideEdge.UnitTests.Infrastructure;

/// <summary>A null of a known column type (records are mapped by constructor, which needs the column type).</summary>
internal sealed record TypedNull(Type Type);

/// <summary>
/// Dapper context over in-memory rows keyed by legacy table and column names (never by C# names). A query's select list
/// is parsed into "column AS alias" items, a data reader is built with one column per alias and the rows of the first
/// FROM table, and Dapper itself materializes the result type. So a select alias that no longer matches a property or
/// constructor parameter of the result type leaves it at its default, as it would against SQL Server.
/// WHERE, ORDER BY, joins and SQL functions are not evaluated: every row of the FROM table is returned, and an
/// expression item takes the value of the first column it references.
/// </summary>
internal sealed partial class TableDapperContext : IDapperContext
{
    private readonly Dictionary<string, List<Dictionary<string, object?>>> _tables = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Statements { get; } = [];

    public TableDapperContext Add(string table, params (string Column, object? Value)[] values)
    {
        if (!_tables.TryGetValue(table, out var rows))
        {
            rows = [];
            _tables[table] = rows;
        }

        rows.Add(values.ToDictionary(v => v.Column, v => v.Value, StringComparer.OrdinalIgnoreCase));
        return this;
    }

    public Task<IReadOnlyList<T>> QueryAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<T>>(Read<T>(sql));

    public Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        Task.FromResult(Read<T>(sql).FirstOrDefault());

    public Task<T?> ExecuteScalarAsync<T>(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default)
    {
        Statements.Add(sql);
        var count = RowsOf(Parse(sql).Table).Count;
        return Task.FromResult((T?)Convert.ChangeType(count, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T), System.Globalization.CultureInfo.InvariantCulture));
    }

    public Task<int> ExecuteAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        throw new NotSupportedException("Reads only.");

    public Task<IReadOnlyList<IReadOnlyList<dynamic>>> QueryResultSetsAsync(string sql, object? param = null, CommandType commandType = CommandType.Text, CancellationToken ct = default) =>
        throw new NotSupportedException("Single result sets only.");

    private List<T> Read<T>(string sql)
    {
        Statements.Add(sql);
        var (list, tableName) = Parse(sql);
        var rows = RowsOf(tableName);
        var items = SplitTopLevel(list).Select(ToItem).ToList();

        using var table = new DataTable();
        foreach (var item in items)
        {
            table.Columns.Add(item.Alias, ColumnType(item.Column, rows));
        }

        foreach (var row in rows)
        {
            table.Rows.Add(items.Select(item => row.GetValueOrDefault(item.Column) is { } value and not TypedNull ? value : DBNull.Value).ToArray());
        }

        using var reader = table.CreateDataReader();
        return reader.Parse<T>().ToList();
    }

    private List<Dictionary<string, object?>> RowsOf(string table) => _tables.GetValueOrDefault(table) ?? [];

    private static Type ColumnType(string column, IEnumerable<Dictionary<string, object?>> rows)
    {
        foreach (var row in rows)
        {
            switch (row.GetValueOrDefault(column))
            {
                case TypedNull typed:
                    return typed.Type;
                case { } value:
                    return value.GetType();
            }
        }

        return typeof(string);
    }

    private static (string List, string Table) Parse(string sql)
    {
        var match = SelectRegex().Match(sql);
        if (!match.Success)
        {
            throw new NotSupportedException("Not a supported SELECT: " + sql);
        }

        return (match.Groups["list"].Value, match.Groups["table"].Value);
    }

    private static (string Column, string Alias) ToItem(string item)
    {
        var alias = AliasRegex().Match(item);
        var expression = alias.Success ? item[..alias.Index] : item;
        var column = ColumnRegex().Match(expression);
        if (!column.Success)
        {
            throw new NotSupportedException("No column in select item: " + item);
        }

        return (column.Groups[1].Value, alias.Success ? alias.Groups[1].Value : column.Groups[1].Value);
    }

    private static IEnumerable<string> SplitTopLevel(string list)
    {
        var depth = 0;
        var quoted = false;
        var current = new StringBuilder();
        foreach (var c in list)
        {
            if (c == '\'')
            {
                quoted = !quoted;
            }
            else if (!quoted && c == '(')
            {
                depth++;
            }
            else if (!quoted && c == ')')
            {
                depth--;
            }
            else if (!quoted && depth == 0 && c == ',')
            {
                yield return current.ToString().Trim();
                current.Clear();
                continue;
            }

            current.Append(c);
        }

        if (current.Length > 0)
        {
            yield return current.ToString().Trim();
        }
    }

    [GeneratedRegex(@"^\s*SELECT\s+(?:DISTINCT\s+)?(?:TOP\s*\(\d+\)\s+)?(?<list>.+?)\s+FROM\s+(?:\[\w+\]\.)?\[(?<table>\w+)\]", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex SelectRegex();

    [GeneratedRegex(@"\s+AS\s+\[?(\w+)\]?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex AliasRegex();

    [GeneratedRegex(@"\[(\w+)\]")]
    private static partial Regex ColumnRegex();
}

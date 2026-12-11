using System.Text;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// Puts SQL text in a form where only layout differences disappear, so a statement moved into a formatted .sql file
/// compares equal to the concatenated C# string it came from, and any other change does not. Comments are removed,
/// a run of whitespace becomes one space, and the space after "(" or before ")", "," or ";" is removed: SQL Server
/// reads all of these the same way. String literals, [bracketed] and "quoted" identifiers are kept character for
/// character, so a change inside them always shows.
/// </summary>
internal static class SqlText
{
    public static string Normalize(string sql)
    {
        ArgumentNullException.ThrowIfNull(sql);

        var output = new StringBuilder(sql.Length);
        var pendingSpace = false;
        var index = 0;
        while (index < sql.Length)
        {
            var current = sql[index];
            if (current == '-' && At(sql, index + 1) == '-')
            {
                var lineEnd = sql.IndexOf('\n', index);
                index = lineEnd < 0 ? sql.Length : lineEnd + 1;
                pendingSpace = true;
                continue;
            }

            if (current == '/' && At(sql, index + 1) == '*')
            {
                index = AfterBlockComment(sql, index);
                pendingSpace = true;
                continue;
            }

            if (char.IsWhiteSpace(current))
            {
                pendingSpace = true;
                index++;
                continue;
            }

            var start = index;
            index = current switch
            {
                '\'' => AfterQuoted(sql, index, '\''),
                '"' => AfterQuoted(sql, index, '"'),
                '[' => AfterQuoted(sql, index, ']'),
                _ => index + 1,
            };

            if (pendingSpace && output.Length > 0 && output[^1] != '(' && current is not (')' or ',' or ';'))
            {
                output.Append(' ');
            }

            pendingSpace = false;
            output.Append(sql, start, index - start);
        }

        return output.ToString();
    }

    private static char At(string sql, int index) => index < sql.Length ? sql[index] : '\0';

    /// <summary>The index after a literal or delimited identifier; a doubled closing character is part of it.</summary>
    private static int AfterQuoted(string sql, int start, char close)
    {
        var index = start + 1;
        while (index < sql.Length)
        {
            if (sql[index] != close)
            {
                index++;
            }
            else if (At(sql, index + 1) == close)
            {
                index += 2;
            }
            else
            {
                return index + 1;
            }
        }

        return sql.Length;
    }

    /// <summary>The index after a block comment; SQL Server allows them to nest.</summary>
    private static int AfterBlockComment(string sql, int start)
    {
        var depth = 0;
        var index = start;
        while (index < sql.Length)
        {
            if (sql[index] == '/' && At(sql, index + 1) == '*')
            {
                depth++;
                index += 2;
            }
            else if (sql[index] == '*' && At(sql, index + 1) == '/')
            {
                depth--;
                index += 2;
                if (depth == 0)
                {
                    return index;
                }
            }
            else
            {
                index++;
            }
        }

        return sql.Length;
    }
}

using System.Data;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence;

namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>
/// The SQL a query class sends, scenario by scenario, checked against a baseline file in Infrastructure/Sql/Baselines.
/// Each command is written with its normalized text (<see cref="SqlText"/>), its type and its parameters, so moving a
/// statement into a .sql file, or reformatting it, keeps the baseline, while a change to the SQL or to a parameter
/// (name, type, size, value) fails the test. To record a deliberate change, run with INSIDEEDGE_UPDATE_SQL_BASELINE=1
/// and review the baseline diff.
/// </summary>
internal sealed partial class SqlBaseline(string name)
{
    public const string UpdateVariable = "INSIDEEDGE_UPDATE_SQL_BASELINE";

    private readonly StringBuilder _text = new();

    /// <summary>
    /// Runs one scenario against a recording context and appends its commands and outcome. The results are what the
    /// commands return, in order (see <see cref="RecordingDapperContext"/>), for the statements that run only when an
    /// earlier one found something.
    /// </summary>
    public Task RunAsync(string scenario, Func<IDapperContext, Task> action, params object?[] results) =>
        RunAsync(scenario, (dapper, _) => action(dapper), results);

    /// <summary>
    /// The same for a query class that also reads with LINQ: the context sends its SQL to the same recording
    /// connection, so the baseline holds the SQL of both.
    /// </summary>
    public async Task RunAsync(string scenario, Func<IDapperContext, AppDbContext, Task> action, params object?[] results)
    {
        var dapper = new RecordingDapperContext(results);
        await using var context = dapper.CreateContext();
        string outcome;
        try
        {
            await action(dapper, context);
            outcome = "completes";
        }
        catch (Exception exception)
        {
            outcome = "throws " + exception.GetType().Name;
        }

        _text.Append("## ").AppendLine(scenario);
        foreach (var command in dapper.Commands)
        {
            Assert.False(
                Placeholder().IsMatch(command.Text),
                $"{scenario}: the SQL still holds a placeholder: {Placeholder().Match(command.Text).Value}");

            _text.Append(command.Type).Append(": ").AppendLine(SqlText.Normalize(command.Text));
            foreach (var parameter in command.Parameters)
            {
                _text.Append("  ").AppendLine(parameter);
            }
        }

        _text.Append("=> ").AppendLine(outcome).AppendLine();
    }

    /// <summary>The rows of a read, one per object, with a column per property (null is DBNull).</summary>
    public static DataTable Rows(params object[] rows)
    {
        var table = new DataTable();
        var properties = rows[0].GetType().GetProperties();
        foreach (var property in properties)
        {
            table.Columns.Add(property.Name, Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType);
        }

        foreach (var row in rows)
        {
            table.Rows.Add([.. properties.Select(p => p.GetValue(row) ?? DBNull.Value)]);
        }

        return table;
    }

    /// <summary>Compares the recorded scenarios with the baseline file, or rewrites it when asked to.</summary>
    public void Verify([CallerFilePath] string callerFile = "")
    {
        var actual = _text.ToString().Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd() + "\n";
        var fileName = name + ".sql.txt";
        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            var directory = Path.Combine(Path.GetDirectoryName(callerFile)!, "Baselines");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, fileName), actual, new UTF8Encoding(false));
            return;
        }

        var expectedPath = Path.Combine(AppContext.BaseDirectory, "Infrastructure", "Sql", "Baselines", fileName);
        Assert.True(File.Exists(expectedPath), $"No SQL baseline {fileName}. Run the test once with {UpdateVariable}=1 and review it.");
        var expected = File.ReadAllText(expectedPath).Replace("\r\n", "\n", StringComparison.Ordinal);
        if (expected == actual)
        {
            return;
        }

        var expectedLines = expected.Split('\n');
        var actualLines = actual.Split('\n');
        var line = 0;
        while (line < expectedLines.Length && line < actualLines.Length && expectedLines[line] == actualLines[line])
        {
            line++;
        }

        var header = expectedLines.Take(line + 1).LastOrDefault(l => l.StartsWith("## ", StringComparison.Ordinal));
        Assert.Fail(
            $"The SQL of {name} differs from its baseline at line {line + 1}, in scenario \"{header?[3..] ?? "(start)"}\".\n" +
            $"Expected: {(line < expectedLines.Length ? expectedLines[line] : "(end of baseline)")}\n" +
            $"Actual:   {(line < actualLines.Length ? actualLines[line] : "(end of output)")}\n" +
            $"If the change is intended, run with {UpdateVariable}=1 and review the baseline diff.");
    }

    [GeneratedRegex(@"/\*\*[A-Za-z0-9:/_-]+\*\*/")]
    private static partial Regex Placeholder();
}

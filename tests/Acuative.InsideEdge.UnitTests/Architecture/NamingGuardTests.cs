using System.Text;
using System.Text.RegularExpressions;

namespace Acuative.InsideEdge.UnitTests.Architecture;

/// <summary>
/// Naming guard (backend-naming-cleanup, task 1.2). Fails when a declared identifier or a file name in
/// <c>src/**</c> contains an abbreviation from the map in
/// <c>.kiro/specs/backend-naming-cleanup/abbreviation-map.md</c> that is not allow-listed.
/// Bug condition exploration test: expected to FAIL until the rename (task 4) is done.
/// Validates: Requirements 1.1, 1.2, 1.3, 2.1, 2.2, 2.3.
/// </summary>
public sealed class NamingGuardTests
{
    // Section 1 of the map: abbreviated token -> full word (matched case-insensitively, whole token only).
    private static readonly Dictionary<string, string> TokenMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Whse"] = "Warehouse", ["Vndr"] = "Vendor", ["Emp"] = "Employee", ["Prod"] = "Product",
        ["Desc"] = "Description", ["Cd"] = "Code", ["Num"] = "Number", ["Ind"] = "Indicator",
        ["Addr"] = "Address", ["Acctng"] = "Accounting", ["Acct"] = "Account", ["Adj"] = "Adjustment",
        ["Amt"] = "Amount", ["Apptmt"] = "Appointment", ["Attn"] = "Attention", ["Bus"] = "Business",
        ["Comp"] = "Compensation", ["Coord"] = "Coordination", ["Corp"] = "Corporate", ["Def"] = "Default",
        ["Dept"] = "Department", ["Dt"] = "Date/DateTime", ["Equip"] = "Equipment", ["Ext"] = "Extension",
        ["Freq"] = "Frequency", ["Hrs"] = "Hours", ["Impl"] = "Implementation", ["Inv"] = "Inventory",
        ["Lat"] = "Latitude", ["Long"] = "Longitude", ["Gt"] = "GreaterThan", ["Le"] = "LessOrEqual",
        ["Len"] = "Length", ["Maint"] = "Maintenance", ["Mfg"] = "Manufacturer", ["Mfr"] = "Manufacturer",
        ["Mkt"] = "Market", ["Mo"] = "Month", ["Msg"] = "Message", ["Pct"] = "Percent", ["Pw"] = "Password",
        ["Temp"] = "Temporary", ["Reg"] = "Registration", ["Rep"] = "Representative",
        ["Req"] = "Required/Requirement", ["Rpt"] = "Report", ["Sched"] = "Schedule", ["Tkt"] = "Ticket",
        ["Uid"] = "UserId", ["Remit"] = "Remittance", ["Cover"] = "Coverage", ["Dev"] = "Developer",
        ["Val"] = "Value", ["Yr"] = "Year", ["Qty"] = "Quantity",
    };

    // Section 5a / 6 context exceptions: tokens allowed only in the named files.
    private static readonly Dictionary<string, HashSet<string>> FileAllowances = new(StringComparer.OrdinalIgnoreCase)
    {
        // Stored procedure parameter names bound by Dapper (newPW, empID, pwExpireDuration, emp_id, ...).
        ["EmployeeAccountRepository.cs"] = new(StringComparer.OrdinalIgnoreCase) { "Pw", "Emp" },
        // 'Desc' means descending in list queries, not Description.
        ["ListQuery.cs"] = new(StringComparer.OrdinalIgnoreCase) { "Desc" },
    };

    private static readonly HashSet<string> ExcludedDirs = new(StringComparer.OrdinalIgnoreCase)
        { "bin", "obj", "logs", "Migrations" };

    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "abstract","as","base","bool","break","byte","case","catch","char","checked","class","const","continue",
        "decimal","default","delegate","do","double","else","enum","event","explicit","extern","false","finally",
        "fixed","float","for","foreach","goto","if","implicit","in","int","interface","internal","is","lock",
        "long","namespace","new","null","object","operator","out","override","params","private","protected",
        "public","readonly","ref","return","sbyte","sealed","short","sizeof","stackalloc","static","string",
        "struct","switch","this","throw","true","try","typeof","uint","ulong","unchecked","unsafe","ushort",
        "using","virtual","void","volatile","while",
    };

    private static readonly Regex TokenRegex = new(@"[A-Z]+(?![a-z])|[A-Z]?[a-z]+|\d+", RegexOptions.Compiled);
    private static readonly Regex IdentRegex = new(@"@?[A-Za-z_][A-Za-z0-9_]*", RegexOptions.Compiled);

    [Fact]
    public void Source_names_contain_no_abbreviation_from_the_map()
    {
        var srcRoot = Path.Combine(FindRepoRoot(), "src");
        var violations = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);

        foreach (var file in EnumerateSourceFiles(srcRoot))
        {
            var fileName = Path.GetFileName(file);
            var allowed = FileAllowances.TryGetValue(fileName, out var set) ? set : null;
            var relative = Path.GetRelativePath(srcRoot, file).Replace('\\', '/');

            // File name (for example VndrTypeEndpoints.cs).
            foreach (var part in Path.GetFileNameWithoutExtension(fileName).Split('.'))
            {
                if (FindTokens(part, allowed).Count > 0)
                    Add(violations, part, $"file {relative}");
            }

            // Declared and used identifiers (type, member, parameter, local names).
            foreach (var name in ExtractIdentifiers(File.ReadAllText(file)))
            {
                var hits = FindTokens(name, allowed);
                if (hits.Count > 0)
                    Add(violations, name, relative);
            }
        }

        if (violations.Count == 0)
            return;

        var report = new StringBuilder();
        report.AppendLine($"{violations.Count} abbreviated names found (see abbreviation-map.md). Fix by renaming, or add an allow-list entry with a reason:");
        foreach (var (name, files) in violations)
        {
            var tokens = string.Join(", ", FindTokens(name, null).Select(t => $"{t}->{TokenMap[t]}"));
            report.AppendLine($"  {name}  [{tokens}]  e.g. {files.First()}{(files.Count > 1 ? $" (+{files.Count - 1} more)" : "")}");
        }

        Assert.Fail(report.ToString());
    }

    private static void Add(SortedDictionary<string, SortedSet<string>> map, string name, string where)
    {
        if (!map.TryGetValue(name, out var set))
            map[name] = set = new SortedSet<string>(StringComparer.Ordinal);
        set.Add(where);
    }

    private static List<string> FindTokens(string name, HashSet<string>? allowed)
    {
        var result = new List<string>();
        foreach (Match m in TokenRegex.Matches(name))
        {
            if (TokenMap.ContainsKey(m.Value) && allowed?.Contains(m.Value) != true)
                result.Add(TokenMap.Keys.First(k => k.Equals(m.Value, StringComparison.OrdinalIgnoreCase)));
        }
        return result;
    }

    private static IEnumerable<string> EnumerateSourceFiles(string root) =>
        Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(root, f)
                .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(ExcludedDirs.Contains));

    /// <summary>
    /// Identifiers outside comments, string and char literals. Identifiers after '.' are skipped, so framework and
    /// third-party member calls (Path.GetTempPath) are not flagged; repo-declared names are still caught at their declaration.
    /// </summary>
    private static IEnumerable<string> ExtractIdentifiers(string text)
    {
        var code = StripCommentsAndLiterals(text);
        foreach (Match m in IdentRegex.Matches(code))
        {
            var name = m.Value.TrimStart('@');
            if (Keywords.Contains(name)) continue;
            var i = m.Index - 1;
            while (i >= 0 && char.IsWhiteSpace(code[i])) i--;
            if (i >= 0 && code[i] == '.' && !(i > 0 && code[i - 1] == '.')) continue;
            yield return name;
        }
    }

    private static string StripCommentsAndLiterals(string s)
    {
        var sb = new StringBuilder(s.Length);
        var i = 0;
        while (i < s.Length)
        {
            var c = s[i];
            var next = i + 1 < s.Length ? s[i + 1] : '\0';
            if (c == '/' && next == '/') { while (i < s.Length && s[i] != '\n') i++; }
            else if (c == '/' && next == '*') { i += 2; while (i + 1 < s.Length && !(s[i] == '*' && s[i + 1] == '/')) i++; i += 2; }
            else if (c == '"' && s.AsSpan(i).StartsWith("\"\"\""))
            {
                var q = 0; while (i + q < s.Length && s[i + q] == '"') q++;
                var end = s.IndexOf(new string('"', q), i + q, StringComparison.Ordinal);
                i = end < 0 ? s.Length : end + q; sb.Append(' ');
            }
            else if (c == '"' || ((c == '@' || c == '$') && (next == '"' || ((next == '@' || next == '$') && i + 2 < s.Length && s[i + 2] == '"'))))
            {
                var verbatim = false;
                while (s[i] != '"') { if (s[i] == '@') verbatim = true; i++; }
                i++;
                while (i < s.Length)
                {
                    if (verbatim && s[i] == '"' && i + 1 < s.Length && s[i + 1] == '"') { i += 2; continue; }
                    if (!verbatim && s[i] == '\\') { i += 2; continue; }
                    if (s[i] == '"') { i++; break; }
                    i++;
                }
                sb.Append(' ');
            }
            else if (c == '\'')
            {
                i++;
                while (i < s.Length && s[i] != '\'') { if (s[i] == '\\') i++; i++; }
                i++; sb.Append(' ');
            }
            else { sb.Append(c); i++; }
        }
        return sb.ToString();
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "src")) &&
                dir.GetFiles("*.slnx").Length + dir.GetFiles("*.sln").Length > 0)
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Repository root (folder with src and a solution file) not found.");
    }
}

using Acuative.InsideEdge.Application.Interfaces.Persistence;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Employee names for the read-only display columns of setup lists (one query per page).</summary>
internal static class EmployeeNames
{
    public static async Task<IReadOnlyDictionary<int, string>> LoadAsync(IDapperContext dapper, IEnumerable<int> ids, CancellationToken ct)
    {
        var distinct = ids.Distinct().ToList();
        if (distinct.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        var rows = await dapper.QueryAsync<EmployeeNameRow>(
            "SELECT [emp_id] AS EmpId, [emp_last_name] AS LastName, [emp_first_name] AS FirstName FROM [dbo].[employee] WHERE [emp_id] IN @ids;",
            new { ids = distinct },
            ct: ct);

        return rows.ToDictionary(r => r.EmpId, r => $"{r.LastName?.Trim()}, {r.FirstName?.Trim()}");
    }

    /// <summary>"{emp_id} - {Last}, {First}", or the id alone when the employee is unknown.</summary>
    public static string AuditName(int empId, IReadOnlyDictionary<int, string> names) =>
        names.TryGetValue(empId, out var name) ? $"{empId} - {name}" : empId.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private sealed class EmployeeNameRow
    {
        public int EmpId { get; set; }
        public string? LastName { get; set; }
        public string? FirstName { get; set; }
    }
}

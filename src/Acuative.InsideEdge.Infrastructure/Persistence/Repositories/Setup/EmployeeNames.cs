using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Employee names for the read-only display columns of setup lists (one query per page).</summary>
internal static class EmployeeNames
{
    public static async Task<IReadOnlyDictionary<int, string>> LoadAsync(AppDbContext context, IEnumerable<int> ids, CancellationToken ct)
    {
        var distinct = ids.Distinct().ToList();
        if (distinct.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        var rows = await context.Set<Employee>()
            .Where(e => distinct.Contains(e.EmployeeId))
            .Select(e => new { e.EmployeeId, e.LastName, e.FirstName })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.EmployeeId, r => $"{r.LastName.Trim()}, {r.FirstName.Trim()}");
    }

    /// <summary>"{emp_id} - {Last}, {First}", or the id alone when the employee is unknown.</summary>
    public static string AuditName(int empId, IReadOnlyDictionary<int, string> names) =>
        names.TryGetValue(empId, out var name) ? $"{empId} - {name}" : empId.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

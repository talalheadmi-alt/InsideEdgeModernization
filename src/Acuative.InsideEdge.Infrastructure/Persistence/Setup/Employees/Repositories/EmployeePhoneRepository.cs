using Acuative.InsideEdge.Application.Setup.Employees.Contracts;
using Acuative.InsideEdge.Application.Setup.Employees.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Employees.Repositories;

/// <summary>
/// Adds, changes and deletes phone numbers of an employee (dbo.emp_phone_num, the table the profile page also edits).
/// The changes are staged; the unit of work saves them and the audit interceptor sets the audit columns.
/// </summary>
public sealed class EmployeePhoneRepository(AppDbContext context) : IEmployeePhoneRepository
{
    public async Task<StagedEmployeePhone> StageAddAsync(int employeeId, EmployeePhoneValues values, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(values);

        var row = new EmployeePhone
        {
            EmployeeId = employeeId,
            Number = values.Number,
            TypeCode = values.TypeCode,
            Extension = values.Extension,
            CarrierId = values.CarrierId,
            Priority = values.Priority
        };
        await context.Set<EmployeePhone>().AddAsync(row, ct);
        return new StagedEmployeePhone(() => row.PhoneId);
    }

    public async Task<bool> StageUpdateAsync(int employeeId, int phoneId, EmployeePhoneValues values, byte[] rowVersion, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(rowVersion);

        var row = await context.Set<EmployeePhone>().FirstOrDefaultAsync(p => p.PhoneId == phoneId && p.EmployeeId == employeeId, ct);
        if (row is null)
        {
            return false;
        }

        // The version the user read: the UPDATE matches it, so a newer change by someone else is a conflict.
        context.Entry(row).Property(p => p.RowVersion).OriginalValue = rowVersion;
        row.Number = values.Number;
        row.TypeCode = values.TypeCode;
        row.Extension = values.Extension;
        row.CarrierId = values.CarrierId;
        row.Priority = values.Priority;
        return true;
    }

    public async Task<bool> StageDeleteAsync(int employeeId, int phoneId, CancellationToken ct = default)
    {
        var row = await context.Set<EmployeePhone>().FirstOrDefaultAsync(p => p.PhoneId == phoneId && p.EmployeeId == employeeId, ct);
        if (row is null)
        {
            return false;
        }

        context.Set<EmployeePhone>().Remove(row);
        return true;
    }
}

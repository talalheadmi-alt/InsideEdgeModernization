using Acuative.InsideEdge.Application.Identity.Profile;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Domain.Common;
using Acuative.InsideEdge.Domain.Setup.Administration;
using Acuative.InsideEdge.Domain.Setup.Employees;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;
using EmployeePhone = Acuative.InsideEdge.Application.Identity.Profile.EmployeePhone;
using EmployeePhoneRow = Acuative.InsideEdge.Infrastructure.Persistence.Tables.EmployeePhone;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

/// <summary>Reads the employee profile and updates the employee's own phone rows (dbo.emp_phone_num).</summary>
public sealed class ProfileRepository(AppDbContext context) : IProfileRepository
{
    public async Task<EmployeeProfile?> GetAsync(int employeeId, CancellationToken ct = default)
    {
        var employee = await (
                from e in context.Set<Employee>().AsNoTracking()
                where e.EmployeeId == employeeId && e.ActiveInd == ActiveFlag.Yes
                join t in context.Set<EmpTitle>() on e.TitleCode equals t.EmpTitleCd into titles
                from title in titles.DefaultIfEmpty()
                join d in context.Set<Department>() on e.DepartmentId equals d.DeptId into departments
                from department in departments.DefaultIfEmpty()
                select new
                {
                    e.EmployeeId,
                    e.FirstName,
                    e.LastName,
                    e.LanId,
                    e.Email,
                    e.TitleCode,
                    TitleName = title == null ? null : title.EmpTitleDesc,
                    e.DepartmentId,
                    DepartmentName = department == null ? null : department.DeptDesc,
                    e.Address1,
                    e.Address2,
                    e.City,
                    e.State,
                    e.Zip,
                    e.Country
                })
            .FirstOrDefaultAsync(ct);

        if (employee is null)
        {
            return null;
        }

        var phones = await (
                from p in context.Set<EmployeePhoneRow>().AsNoTracking()
                where p.EmployeeId == employeeId
                join t in context.Set<EmpPhoneType>() on p.TypeCode equals t.EmpPhoneTypeCd into types
                from type in types.DefaultIfEmpty()
                orderby p.Priority, p.PhoneId
                select new { p.PhoneId, p.TypeCode, TypeName = type == null ? null : type.EmpPhoneTypeDesc, p.Number, p.Extension, p.RowVersion })
            .ToListAsync(ct);

        return new EmployeeProfile(
            employee.EmployeeId,
            employee.FirstName,
            employee.LastName,
            Clean(employee.LanId),
            Clean(employee.Email),
            Clean(employee.TitleCode),
            Clean(employee.TitleName),
            Clean(employee.DepartmentId),
            Clean(employee.DepartmentName),
            new ProfileAddress(Clean(employee.Address1), Clean(employee.Address2), Clean(employee.City), Clean(employee.State), Clean(employee.Zip), Clean(employee.Country)),
            phones.Select(p => new EmployeePhone(p.PhoneId, Clean(p.TypeCode), Clean(p.TypeName), p.Number.Trim(), Clean(p.Extension), p.RowVersion)).ToList());
    }

    public async Task<bool> StagePhoneChangesAsync(int employeeId, IReadOnlyList<PhoneChange> changes, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(changes);

        var ids = changes.Select(c => c.PhoneId).ToList();
        var rows = await context.Set<EmployeePhoneRow>()
            .Where(p => p.EmployeeId == employeeId && ids.Contains(p.PhoneId))
            .ToListAsync(ct);

        if (rows.Count != ids.Count)
        {
            return false;
        }

        foreach (var change in changes)
        {
            var row = rows.Single(p => p.PhoneId == change.PhoneId);
            // The version the user read: the UPDATE matches it, so a newer change by someone else is a conflict.
            context.Entry(row).Property(p => p.RowVersion).OriginalValue = change.RowVersion;
            row.Number = change.Number;
            row.Extension = change.Extension;
        }

        return true;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Application.Setup.Inventory.Persistence;
using Acuative.InsideEdge.Domain.Setup.Geography;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Queries;

/// <summary>
/// Read-only queries over the legacy warehouse, employee, employee type, country, state and bin tables, as LINQ queries.
/// </summary>
public sealed class WarehouseQueries(AppDbContext context) : IWarehouseQueries
{
    public Task<bool> IsActiveCountryAsync(string country, CancellationToken ct = default) =>
        context.Set<Country>().AnyAsync(c => c.CountryCode == country && c.ActiveInd == "Y", ct);

    public async Task<EmployeeFacts?> FindEmployeeAsync(int empId, CancellationToken ct = default)
    {
        if (!await context.Set<Employee>().AnyAsync(e => e.EmployeeId == empId, ct))
        {
            return null;
        }

        var types = await context.Set<EmployeeEmployeeType>()
            .Where(t => t.EmployeeId == empId)
            .Select(t => t.EmployeeTypeCode.TrimEnd())
            .ToListAsync(ct);
        return new EmployeeFacts(empId, types);
    }

    public Task<int?> FindOtherNonDepotWarehouseAsync(int empId, int? excludeWhseId, CancellationToken ct = default) =>
        context.Set<Warehouse>()
            .Where(w => w.EmpId == empId && w.DepotInd == "N" && (excludeWhseId == null || w.WhseId != excludeWhseId))
            .OrderBy(w => w.WhseId)
            .Select(w => (int?)w.WhseId)
            .FirstOrDefaultAsync(ct);

    public Task<int> CountTestRoomsAsync(int parentWhseId, int? excludeWhseId, CancellationToken ct = default) =>
        context.Set<Warehouse>().CountAsync(
            w => w.ParentWhseId == parentWhseId && w.TestroomInd == "Y" && (excludeWhseId == null || w.WhseId != excludeWhseId),
            ct);

    public Task<WarehouseFacts?> FindWarehouseAsync(int whseId, CancellationToken ct = default) =>
        context.Set<Warehouse>()
            .Where(w => w.WhseId == whseId)
            .Select(w => new WarehouseFacts(w.WhseId, w.ActiveInd.TrimEnd(), w.EmpId, w.ParentWhseId))
            .SingleOrDefaultAsync(ct);

    public Task<bool> BinExistsAsync(string rack, byte upright, string shelf, CancellationToken ct = default) =>
        context.Set<Bin>().AnyAsync(b => b.Rack == rack && b.Upright == upright && b.Shelf == shelf, ct);

    /// <summary>The test rooms of a parent warehouse; a blank test room indicator reads as "N".</summary>
    public async Task<IReadOnlyList<SubWarehouseDto>> GetSubWarehousesAsync(int parentWhseId, CancellationToken ct = default) =>
        await context.Set<Warehouse>()
            .Where(w => w.EmpId == null && w.ParentWhseId == parentWhseId)
            .OrderBy(w => w.WhseId)
            .Select(w => new SubWarehouseDto(
                w.WhseId,
                w.WhseDesc,
                w.TestroomInd.TrimEnd() == "" ? "N" : w.TestroomInd.TrimEnd(),
                w.WhsePhoneNum.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ParentWarehouseOption>> GetParentWarehousesAsync(CancellationToken ct = default) =>
        await context.Set<Warehouse>()
            .Where(w => w.ActiveInd == "Y" && w.EmpId == null && w.ParentWhseId == null)
            .OrderBy(w => w.WhseId)
            .Select(w => new ParentWarehouseOption(w.WhseId, w.WhseDesc, w.WhseAddr1, w.WhseCity, w.WhseState!.TrimEnd(), w.WhseZip!.TrimEnd()))
            .ToListAsync(ct);

    /// <summary>Every named employee, once per employee type.</summary>
    public async Task<IReadOnlyList<WarehouseEmployeeOption>> GetEmployeesAsync(CancellationToken ct = default) =>
        await (
                from employee in context.Set<Employee>()
                join employeeType in context.Set<EmployeeEmployeeType>() on employee.EmployeeId equals employeeType.EmployeeId
                where employee.LastName != ""
                orderby employee.EmployeeId, employeeType.EmployeeTypeCode
                select new WarehouseEmployeeOption(
                    employee.EmployeeId,
                    employee.LastName.TrimEnd() + ", " + employee.FirstName.TrimEnd(),
                    employeeType.EmployeeTypeCode.TrimEnd(),
                    employee.ActiveInd.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<WarehouseCountryOption>> GetCountriesAsync(CancellationToken ct = default) =>
        await context.Set<Country>()
            .Where(c => c.ActiveInd == "Y")
            .OrderBy(c => c.CountryName)
            .ThenBy(c => c.CountryCode)
            .Select(c => new WarehouseCountryOption(c.CountryCode.TrimEnd(), c.CountryName, c.ZipMask, c.PhoneMask, c.StateReqInd.TrimEnd()))
            .ToListAsync(ct);

    /// <summary>The active states, of one country when it is given.</summary>
    public async Task<IReadOnlyList<WarehouseStateOption>> GetStatesAsync(string? country, CancellationToken ct = default) =>
        await context.Set<State>()
            .Where(s => s.ActiveInd == "Y" && (country == null || s.Country == country))
            .OrderBy(s => s.StateName)
            .ThenBy(s => s.StateCode)
            .Select(s => new WarehouseStateOption(s.StateCode.TrimEnd(), s.StateName, s.Country.TrimEnd()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> GetBinRacksAsync(CancellationToken ct = default) =>
        await context.Set<Bin>().Select(b => b.Rack.TrimEnd()).Distinct().OrderBy(rack => rack).ToListAsync(ct);

    public async Task<IReadOnlyList<byte>> GetBinUprightsAsync(CancellationToken ct = default) =>
        await context.Set<Bin>().Select(b => b.Upright).Distinct().OrderBy(upright => upright).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> GetBinShelvesAsync(CancellationToken ct = default) =>
        await context.Set<Bin>().Select(b => b.Shelf.TrimEnd()).Distinct().OrderBy(shelf => shelf).ToListAsync(ct);

    /// <summary>The bin locations, of one rack and of one upright when they are given.</summary>
    public async Task<IReadOnlyList<BinLocationOption>> GetBinLocationsAsync(string? rack, byte? upright, CancellationToken ct = default) =>
        await context.Set<Bin>()
            .Where(b => (rack == null || b.Rack == rack) && (upright == null || b.Upright == upright))
            .OrderBy(b => b.Rack)
            .ThenBy(b => b.Upright)
            .ThenBy(b => b.Shelf)
            .Select(b => new BinLocationOption(b.Rack.TrimEnd(), b.Upright, b.Shelf.TrimEnd()))
            .ToListAsync(ct);
}

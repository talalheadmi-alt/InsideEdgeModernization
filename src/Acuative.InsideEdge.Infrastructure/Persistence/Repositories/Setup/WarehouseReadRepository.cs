using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>
/// Generic paged/keyed reads of dbo.warehouse, plus the display names of the employee, the parent warehouse and the
/// last updater (read for the rows of the page only).
/// </summary>
public sealed class WarehouseReadRepository(AppDbContext context, IDapperContext dapper) : DapperReadRepository<Warehouse>(context, dapper)
{
    public override async Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default)
    {
        var page = await base.GetPageAsync<TDto>(request, ct);
        if (page.IsSuccess && page.Value.Items is IReadOnlyList<WarehouseDto> rows)
        {
            await EnrichAsync(rows, ct);
        }

        return page;
    }

    public override async Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class
    {
        var dto = await base.GetByKeyAsync<TDto>(keyValues, ct);
        if (dto is WarehouseDto row)
        {
            await EnrichAsync([row], ct);
        }

        return dto;
    }

    private async Task EnrichAsync(IReadOnlyList<WarehouseDto> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var names = await EmployeeNames.LoadAsync(
            Context, rows.Select(r => r.LastUpdateUserId).Concat(rows.Where(r => r.EmpId is not null).Select(r => r.EmpId!.Value)), ct);

        var parentIds = rows.Where(r => r.ParentWhseId is not null).Select(r => r.ParentWhseId!.Value).Distinct().ToList();
        var parents = parentIds.Count == 0
            ? new Dictionary<int, string>()
            : await Context.Set<Warehouse>()
                .Where(w => parentIds.Contains(w.WhseId))
                .Select(w => new { w.WhseId, w.WhseDesc })
                .ToDictionaryAsync(w => w.WhseId, w => w.WhseDesc, ct);

        foreach (var row in rows)
        {
            row.EmployeeName = row.EmpId is { } empId ? names.GetValueOrDefault(empId) : null;
            row.ParentWhseDesc = row.ParentWhseId is { } parentId ? parents.GetValueOrDefault(parentId) : null;
            row.LastUpdateUserName = EmployeeNames.AuditName(row.LastUpdateUserId, names);
        }
    }
}

using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Generic paged/keyed reads of dbo.manufacturer plus the last updater's name (read for the rows of the page only).</summary>
public sealed class ManufacturerReadRepository(AppDbContext context, IDapperContext dapper) : DapperReadRepository<Manufacturer>(context, dapper)
{
    public override async Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default)
    {
        var page = await base.GetPageAsync<TDto>(request, ct);
        if (page.IsSuccess && page.Value.Items is IReadOnlyList<ManufacturerDto> rows)
        {
            await EnrichAsync(rows, ct);
        }

        return page;
    }

    public override async Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class
    {
        var dto = await base.GetByKeyAsync<TDto>(keyValues, ct);
        if (dto is ManufacturerDto row)
        {
            await EnrichAsync([row], ct);
        }

        return dto;
    }

    private async Task EnrichAsync(IReadOnlyList<ManufacturerDto> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var names = await EmployeeNames.LoadAsync(Context, rows.Select(r => r.LastUpdateUserId), ct);
        foreach (var row in rows)
        {
            row.LastUpdateUserName = EmployeeNames.AuditName(row.LastUpdateUserId, names);
        }
    }
}

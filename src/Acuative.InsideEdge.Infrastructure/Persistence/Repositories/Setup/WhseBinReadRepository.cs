using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Generic reads of dbo.whse_bin plus the "{emp_id} - {Last}, {First}" name of the last updater.</summary>
public sealed class WhseBinReadRepository(AppDbContext context, IDapperContext dapper) : DapperReadRepository<WhseBin>(context, dapper)
{
    public override async Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default)
    {
        var page = await base.GetPageAsync<TDto>(request, ct);
        if (page.IsSuccess && page.Value.Items is IReadOnlyList<WhseBinDto> rows)
        {
            await EnrichAsync(rows, ct);
        }

        return page;
    }

    public override async Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class
    {
        var dto = await base.GetByKeyAsync<TDto>(keyValues, ct);
        if (dto is WhseBinDto row)
        {
            await EnrichAsync([row], ct);
        }

        return dto;
    }

    private async Task EnrichAsync(IReadOnlyList<WhseBinDto> rows, CancellationToken ct)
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

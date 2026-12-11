using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Generic reads of dbo.cc_rpt_client_inventory plus the client and last updater names of the rows read.</summary>
public sealed class CcRptClientInventoryReadRepository(AppDbContext context, IDapperContext dapper)
    : DapperReadRepository<CcRptClientInventory>(context, dapper)
{
    public override async Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default)
    {
        var page = await base.GetPageAsync<TDto>(request, ct);
        if (page.IsSuccess && page.Value.Items is IReadOnlyList<CcRptClientInventoryDto> rows)
        {
            await EnrichAsync(rows, ct);
        }

        return page;
    }

    public override async Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class
    {
        var dto = await base.GetByKeyAsync<TDto>(keyValues, ct);
        if (dto is CcRptClientInventoryDto row)
        {
            await EnrichAsync([row], ct);
        }

        return dto;
    }

    private async Task EnrichAsync(IReadOnlyList<CcRptClientInventoryDto> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var users = await EmployeeNames.LoadAsync(Context, rows.Select(r => r.LastUpdateUserId), ct);
        var clients = await ClientNames.LoadAsync(Context, rows.Select(r => r.ClientId), ct);
        foreach (var row in rows)
        {
            row.ClientName = clients.GetValueOrDefault(row.ClientId);
            row.LastUpdateUserName = EmployeeNames.AuditName(row.LastUpdateUserId, users);
        }
    }
}

/// <summary>Generic reads of dbo.cc_rpt_client_receiving plus the client and last updater names of the rows read.</summary>
public sealed class CcRptClientReceivingReadRepository(AppDbContext context, IDapperContext dapper)
    : DapperReadRepository<CcRptClientReceiving>(context, dapper)
{
    public override async Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default)
    {
        var page = await base.GetPageAsync<TDto>(request, ct);
        if (page.IsSuccess && page.Value.Items is IReadOnlyList<CcRptClientReceivingDto> rows)
        {
            await EnrichAsync(rows, ct);
        }

        return page;
    }

    public override async Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class
    {
        var dto = await base.GetByKeyAsync<TDto>(keyValues, ct);
        if (dto is CcRptClientReceivingDto row)
        {
            await EnrichAsync([row], ct);
        }

        return dto;
    }

    private async Task EnrichAsync(IReadOnlyList<CcRptClientReceivingDto> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var users = await EmployeeNames.LoadAsync(Context, rows.Select(r => r.LastUpdateUserId), ct);
        var clients = await ClientNames.LoadAsync(Context, rows.Select(r => r.ClientId), ct);
        foreach (var row in rows)
        {
            row.ClientName = clients.GetValueOrDefault(row.ClientId);
            row.LastUpdateUserName = EmployeeNames.AuditName(row.LastUpdateUserId, users);
        }
    }
}

using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using Acuative.InsideEdge.SharedKernel.Paging;
using Acuative.InsideEdge.SharedKernel.Results;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Setup;

/// <summary>Generic paged/keyed reads of dbo.vendor plus the type and terms descriptions and the last updater's name.</summary>
public sealed class VendorReadRepository(AppDbContext context, IDapperContext dapper) : DapperReadRepository<Vendor>(context, dapper)
{
    public override async Task<Result<PagedResult<TDto>>> GetPageAsync<TDto>(PageRequest request, CancellationToken ct = default)
    {
        var page = await base.GetPageAsync<TDto>(request, ct);
        if (page.IsSuccess && page.Value.Items is IReadOnlyList<VendorDto> rows)
        {
            await EnrichAsync(rows, ct);
        }

        return page;
    }

    public override async Task<TDto?> GetByKeyAsync<TDto>(object[] keyValues, CancellationToken ct = default) where TDto : class
    {
        var dto = await base.GetByKeyAsync<TDto>(keyValues, ct);
        if (dto is VendorDto row)
        {
            await EnrichAsync([row], ct);
        }

        return dto;
    }

    private async Task EnrichAsync(IReadOnlyList<VendorDto> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var queries = new VendorQueries(Context);
        var types = await queries.GetVendorTypeNamesAsync(ct);
        var terms = await queries.GetTermsNamesAsync(ct);
        var names = await EmployeeNames.LoadAsync(Context, rows.Select(r => r.LastUpdateUserId), ct);
        foreach (var row in rows)
        {
            row.VndrTypeDesc = types.GetValueOrDefault(row.VndrTypeCd.Trim());
            row.TermsCdDesc = terms.GetValueOrDefault(row.TermsCd.Trim());
            row.LastUpdateUserName = EmployeeNames.AuditName(row.LastUpdateUserId, names);
        }
    }
}

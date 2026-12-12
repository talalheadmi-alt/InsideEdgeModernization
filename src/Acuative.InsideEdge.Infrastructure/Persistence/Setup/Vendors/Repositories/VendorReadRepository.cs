using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Domain.Setup.Vendors;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;
using Acuative.InsideEdge.Infrastructure.Persistence.Setup.Vendors.Queries;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Vendors.Repositories;

/// <summary>Generic paged/keyed reads of dbo.vendor plus the type and terms descriptions and the last updater's name.</summary>
public sealed class VendorReadRepository(AppDbContext context, IDapperContext dapper) : EnrichedReadRepository<Vendor, VendorDto>(context, dapper)
{
    protected override async Task EnrichAsync(IReadOnlyList<VendorDto> rows, CancellationToken ct)
    {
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

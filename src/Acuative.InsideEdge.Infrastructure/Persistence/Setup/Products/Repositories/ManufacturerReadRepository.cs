using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Products.Contracts;
using Acuative.InsideEdge.Domain.Setup.Products;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Products.Repositories;

/// <summary>Generic paged/keyed reads of dbo.manufacturer plus the last updater's name (read for the rows of the page only).</summary>
public sealed class ManufacturerReadRepository(AppDbContext context, IDapperContext dapper) : EnrichedReadRepository<Manufacturer, ManufacturerDto>(context, dapper)
{
    protected override async Task EnrichAsync(IReadOnlyList<ManufacturerDto> rows, CancellationToken ct)
    {
        var names = await EmployeeNames.LoadAsync(Context, rows.Select(r => r.LastUpdateUserId), ct);
        foreach (var row in rows)
        {
            row.LastUpdateUserName = EmployeeNames.AuditName(row.LastUpdateUserId, names);
        }
    }
}

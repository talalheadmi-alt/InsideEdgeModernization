using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Inventory.Contracts;
using Acuative.InsideEdge.Domain.Setup.Inventory;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.Inventory.Repositories;

/// <summary>Generic reads of dbo.whse_bin plus the "{emp_id} - {Last}, {First}" name of the last updater.</summary>
public sealed class WhseBinReadRepository(AppDbContext context, IDapperContext dapper) : EnrichedReadRepository<WhseBin, WhseBinDto>(context, dapper)
{
    protected override async Task EnrichAsync(IReadOnlyList<WhseBinDto> rows, CancellationToken ct)
    {
        var names = await EmployeeNames.LoadAsync(Context, rows.Select(r => r.LastUpdateUserId), ct);
        foreach (var row in rows)
        {
            row.LastUpdateUserName = EmployeeNames.AuditName(row.LastUpdateUserId, names);
        }
    }
}

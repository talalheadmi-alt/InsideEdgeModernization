using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.AutomatedReports.Contracts;
using Acuative.InsideEdge.Domain.Setup.AutomatedReports;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Setup.AutomatedReports.Repositories;

/// <summary>Generic reads of dbo.cc_rpt_client_inventory plus the client and last updater names of the rows read.</summary>
public sealed class CcRptClientInventoryReadRepository(AppDbContext context, IDapperContext dapper)
    : EnrichedReadRepository<CcRptClientInventory, CcRptClientInventoryDto>(context, dapper)
{
    protected override async Task EnrichAsync(IReadOnlyList<CcRptClientInventoryDto> rows, CancellationToken ct)
    {
        var users = await EmployeeNames.LoadAsync(Context, rows.Select(r => r.LastUpdateUserId), ct);
        var clients = await ClientNames.LoadAsync(Context, rows.Select(r => r.ClientId), ct);
        foreach (var row in rows)
        {
            row.ClientName = clients.GetValueOrDefault(row.ClientId);
            row.LastUpdateUserName = EmployeeNames.AuditName(row.LastUpdateUserId, users);
        }
    }
}

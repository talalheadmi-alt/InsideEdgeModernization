using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.ScrollingReports.Persistence;
using Acuative.InsideEdge.Infrastructure.Persistence.Repositories.Rows;
using Dapper;

namespace Acuative.InsideEdge.Infrastructure.Persistence.ScrollingReports.Queries;

/// <summary>Open Staging Tickets (legacy TicketComponent): usp_OpenStagingTickets_Get_Data.</summary>
public sealed class OpenStagingTicketQueries(IDapperContext dapper) : IOpenStagingTicketQueries
{
    public async Task<IReadOnlyList<OpenStagingTicketRow>> GetTicketsAsync(int warehouseId, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@whse_id", warehouseId, DbType.Int32);
        var rows = await dapper.QueryAsync<dynamic>("dbo.usp_OpenStagingTickets_Get_Data", parameters, CommandType.StoredProcedure, ct);
        return rows.Select(item =>
            {
                var row = LegacyRow.Of((object)item);
                return new OpenStagingTicketRow(
                    LegacyRow.Int(row, "order_num"),
                    LegacyRow.IntOrNull(row, "ops_tkt_num"),
                    LegacyRow.Text(row, "due_date"),
                    LegacyRow.Text(row, "hold_ind"),
                    LegacyRow.Text(row, "status_desc"),
                    LegacyRow.Text(row, "stagng_dt"),
                    LegacyRow.Int(row, "ols_tkt_num"),
                    LegacyRow.Text(row, "office_cd"),
                    LegacyRow.Text(row, "service_type_desc"),
                    LegacyRow.Text(row, "ClientContract"),
                    LegacyRow.Text(row, "site_name"),
                    LegacyRow.Text(row, "site_details"),
                    LegacyRow.Text(row, "ScheduledTo"),
                    LegacyRow.Text(row, "scheduld_dt"),
                    LegacyRow.Text(row, "escalation_ind"));
            })
            .ToList();
    }
}

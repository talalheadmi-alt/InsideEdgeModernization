using System.Data;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Utilities.Contracts;
using Acuative.InsideEdge.Application.Utilities.Persistence;
using Acuative.InsideEdge.Domain.Setup.Clients;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using Acuative.InsideEdge.Infrastructure.Persistence.Tables;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Acuative.InsideEdge.Infrastructure.Persistence.Utilities.Queries;

/// <summary>
/// Mass Update Labor Comments. The reads are LINQ over the legacy status, service_type, cc_billing_service, order_labor,
/// order_labor_comments and orders tables (legacy TicketComponent SQL_STATUS, SQL_GET_LABOR_SERVICE_TYPE and
/// SQL_GET_LABOR_TICKET_FOR_COMMENT_UPDATE); the update is usp_UpdateOrderLaborComment, one call per ticket inside the
/// caller's transaction.
/// </summary>
public sealed class LaborCommentQueries(AppDbContext context, IDapperContext dapper) : ILaborCommentQueries, ILaborCommentStore
{
    private const string All = "ALL";

    public async Task<IReadOnlyList<UtilityCodeOption>> GetStatusesAsync(CancellationToken ct = default) =>
        (await context.Set<Status>()
            .AsNoTracking()
            .Where(s => s.StatusTypeInd == "L" && s.ActiveInd == "Y" && s.StatusCd != "C" && s.StatusCd != "X")
            .OrderBy(s => s.StatusCd)
            .Select(s => new { s.StatusCd, s.StatusDesc })
            .ToListAsync(ct))
        .Select(s => new UtilityCodeOption(s.StatusCd.TrimEnd(), s.StatusDesc.TrimEnd()))
        .ToList();

    public async Task<IReadOnlyList<UtilityCodeOption>> GetServiceTypesAsync(int clientId, string contractCode, CancellationToken ct = default) =>
        (await (
                from billing in context.Set<ClientBillingService>().AsNoTracking()
                join type in context.Set<ServiceType>().AsNoTracking() on billing.ServiceTypeCode equals type.ServiceTypeCd
                where billing.ClientId == clientId
                    && billing.ContractCode == contractCode
                    && type.TktTypeInd == "L"
                    && type.ActiveInd == "Y"
                select new { type.ServiceTypeCd, type.ServiceTypeDesc })
            .ToListAsync(ct))
        .Select(t => new UtilityCodeOption(t.ServiceTypeCd.TrimEnd(), t.ServiceTypeDesc.TrimEnd()))
        .ToList();

    public async Task<IReadOnlyList<LaborCommentTicketDto>> GetTicketsAsync(
        int clientId, string contractCode, string serviceTypeCode, string statusCode, string commentTypeCode, CancellationToken ct = default)
    {
        var allServiceTypes = serviceTypeCode == All;
        var allStatuses = statusCode == All;
        var rows = await (
                from labor in context.Set<OrderLabor>().AsNoTracking()
                join comment in context.Set<OrderLaborComment>().AsNoTracking().Where(c => c.CommentTypeCode == commentTypeCode)
                    on labor.OlsTicketNumber equals comment.OlsTicketNumber into comments
                from comment in comments.DefaultIfEmpty()
                join status in context.Set<Status>().AsNoTracking().Where(s => s.StatusTypeInd == "L") on labor.StatusCode equals status.StatusCd
                join type in context.Set<ServiceType>().AsNoTracking() on labor.ServiceTypeCode equals type.ServiceTypeCd
                join order in context.Set<Order>().AsNoTracking() on labor.OrderNumber equals order.OrderNumber
                where labor.ClientId == clientId
                    && labor.ContractCode == contractCode
                    && (allServiceTypes || labor.ServiceTypeCode == serviceTypeCode)
                    && (allStatuses || labor.StatusCode == statusCode)
                    && labor.StatusCode != "C"
                    && labor.StatusCode != "X"
                    && labor.MobileStatusIndicator == null
                    && labor.PreviousOlsTicketNumber == null
                select new
                {
                    labor.OlsTicketNumber,
                    labor.OrderNumber,
                    labor.ServiceTypeCode,
                    type.ServiceTypeDesc,
                    labor.StatusCode,
                    status.StatusDesc,
                    labor.OrderLaborTypeCode,
                    Comments = comment == null ? null : comment.Comments,
                    RowVersion = comment == null ? null : comment.RowVersion,
                    order.SiteName,
                    order.SiteAddress1,
                    order.SiteCity,
                    order.SiteState,
                    order.SiteZip,
                })
            .ToListAsync(ct);

        return rows
            .Select(r => new LaborCommentTicketDto(
                r.OlsTicketNumber,
                r.OrderNumber,
                r.ServiceTypeCode.TrimEnd(),
                r.ServiceTypeDesc.TrimEnd(),
                r.StatusCode.TrimEnd(),
                r.StatusDesc.TrimEnd(),
                r.OrderLaborTypeCode.TrimEnd(),
                r.Comments,
                r.RowVersion,
                r.SiteName.TrimEnd(),
                r.SiteAddress1.TrimEnd(),
                r.SiteCity.TrimEnd(),
                r.SiteState?.TrimEnd(),
                r.SiteZip.TrimEnd()))
            .ToList();
    }

    public async Task<bool> UpdateCommentAsync(
        int ticketNumber, byte[]? rowVersion, string commentTypeCode, string comment, int userId, CancellationToken ct = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@tkt_num", ticketNumber, DbType.Int32);
        parameters.Add("@last_update_userid", userId, DbType.Int32);
        parameters.Add("@curr_timestamp", rowVersion, DbType.Binary, size: 8);
        parameters.Add("@failed", 0, DbType.Int32, ParameterDirection.Output);
        parameters.Add("@comment_type_cd", commentTypeCode, DbType.AnsiStringFixedLength, size: 16);
        parameters.Add("@comment", comment, DbType.AnsiString, size: 3000);
        await dapper.ExecuteAsync("dbo.usp_UpdateOrderLaborComment", parameters, CommandType.StoredProcedure, ct);
        return (parameters.Get<int?>("@failed") ?? 0) == 0;
    }
}

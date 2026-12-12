using Acuative.InsideEdge.Application.Utilities.Contracts;

namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

/// <summary>Read-only queries of the Mass Update Labor Comments screen (legacy TicketComponent).</summary>
public interface ILaborCommentQueries
{
    /// <summary>Active labor ('L') statuses except C and X (legacy SQL_STATUS, rows C and X removed by the form).</summary>
    Task<IReadOnlyList<UtilityCodeOption>> GetStatusesAsync(CancellationToken ct = default);

    /// <summary>Active labor service types billed on the client contract (legacy SQL_GET_LABOR_SERVICE_TYPE).</summary>
    Task<IReadOnlyList<UtilityCodeOption>> GetServiceTypesAsync(int clientId, string contractCode, CancellationToken ct = default);

    /// <summary>Legacy SQL_GET_LABOR_TICKET_FOR_COMMENT_UPDATE; "ALL" for service type or status means every one.</summary>
    Task<IReadOnlyList<LaborCommentTicketDto>> GetTicketsAsync(
        int clientId, string contractCode, string serviceTypeCode, string statusCode, string commentTypeCode, CancellationToken ct = default);
}

/// <summary>Writes of the Mass Update Labor Comments screen: usp_UpdateOrderLaborComment.</summary>
public interface ILaborCommentStore
{
    /// <summary>Updates one ticket; false when the procedure reported it as failed (the comment changed since it was read).</summary>
    Task<bool> UpdateCommentAsync(int ticketNumber, byte[]? rowVersion, string commentTypeCode, string comment, int userId, CancellationToken ct = default);
}

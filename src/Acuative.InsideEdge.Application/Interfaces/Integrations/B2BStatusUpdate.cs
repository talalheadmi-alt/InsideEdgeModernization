namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record B2BStatusUpdate(
    int ServiceRequestId,
    string OrderNumber,
    int TicketNumber,
    string OrderStatus,
    string TicketStatus,
    DateTimeOffset ChangedAt);

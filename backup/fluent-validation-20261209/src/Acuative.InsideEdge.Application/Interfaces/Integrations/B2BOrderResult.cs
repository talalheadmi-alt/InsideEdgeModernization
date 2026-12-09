namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record B2BOrderResult(
    int ResultCode,
    string? Message,
    string? OrderNumber,
    int? TicketNumber,
    int? SiteId,
    bool IsNewSite) : B2BResult(ResultCode, Message);

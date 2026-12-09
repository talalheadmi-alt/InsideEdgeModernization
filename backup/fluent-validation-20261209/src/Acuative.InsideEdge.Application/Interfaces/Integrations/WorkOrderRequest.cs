namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record WorkOrderRequest(
    int LaborTicketNumber,
    int TemplateId,
    int ProjectId,
    int TypeOfWorkId,
    string Title,
    string Description);

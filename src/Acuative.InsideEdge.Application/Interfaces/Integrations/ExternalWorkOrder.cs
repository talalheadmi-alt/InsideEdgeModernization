namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public sealed record ExternalWorkOrder(int WorkOrderId, string Status, string? SubStatus);

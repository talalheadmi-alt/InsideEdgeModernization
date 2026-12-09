namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public interface IWorkMarketplace
{
    Task<ExternalWorkOrder> CreateWorkOrderAsync(WorkOrderRequest request, CancellationToken ct = default);
    Task<ExternalWorkOrder?> GetWorkOrderAsync(int workOrderId, CancellationToken ct = default);
    Task SetPurchaseOrderNumberAsync(int workOrderId, string purchaseOrderNumber, CancellationToken ct = default);
}

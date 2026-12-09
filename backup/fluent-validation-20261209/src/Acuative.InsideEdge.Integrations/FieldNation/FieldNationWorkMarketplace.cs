using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.FieldNation;

public sealed class FieldNationWorkMarketplace(HttpClient http, IOptions<FieldNationOptions> options) : IWorkMarketplace
{
    private readonly HttpClient _http = http;
    private readonly FieldNationOptions _options = options.Value;

    public Task<ExternalWorkOrder> CreateWorkOrderAsync(WorkOrderRequest request, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<ExternalWorkOrder?> GetWorkOrderAsync(int workOrderId, CancellationToken ct = default) => throw new NotImplementedException();
    public Task SetPurchaseOrderNumberAsync(int workOrderId, string purchaseOrderNumber, CancellationToken ct = default) => throw new NotImplementedException();
}

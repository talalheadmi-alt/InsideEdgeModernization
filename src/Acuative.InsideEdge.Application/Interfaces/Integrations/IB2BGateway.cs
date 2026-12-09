namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public interface IB2BGateway
{
    Task<B2BOrderResult> SubmitOrderAsync(int profileId, string requestXml, CancellationToken ct = default);
    Task<B2BResult> UpdateOrderAsync(int profileId, string updateXml, CancellationToken ct = default);
    Task<B2BResult> CancelOrderAsync(int profileId, string orderNumber, CancellationToken ct = default);
    Task<IReadOnlyList<B2BStatusUpdate>> GetPendingStatusUpdatesAsync(int profileId, CancellationToken ct = default);
}

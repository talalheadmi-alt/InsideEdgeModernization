using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.B2B;

public sealed class B2BGateway(IConfiguration configuration, IOptions<B2BOptions> options) : IB2BGateway
{
    private readonly B2BOptions _options = options.Value;
    private readonly string _connectionString =
        configuration.GetConnectionString(options.Value.ConnectionStringName) ?? string.Empty;

    public Task<B2BOrderResult> SubmitOrderAsync(int profileId, string requestXml, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<B2BResult> UpdateOrderAsync(int profileId, string updateXml, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<B2BResult> CancelOrderAsync(int profileId, string orderNumber, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<IReadOnlyList<B2BStatusUpdate>> GetPendingStatusUpdatesAsync(int profileId, CancellationToken ct = default) => throw new NotImplementedException();
}

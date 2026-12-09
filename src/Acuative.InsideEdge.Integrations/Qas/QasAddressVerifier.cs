using Acuative.InsideEdge.Application.Interfaces.Integrations;
using Microsoft.Extensions.Options;

namespace Acuative.InsideEdge.Integrations.Qas;

public sealed class QasAddressVerifier(IOptions<QasOptions> options) : IAddressVerifier
{
    private readonly QasOptions _options = options.Value;

    public Task<AddressVerificationResult> VerifyAsync(AddressToVerify address, CancellationToken ct = default)
        => throw new NotImplementedException();
}

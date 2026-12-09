namespace Acuative.InsideEdge.Application.Interfaces.Integrations;

public interface IAddressVerifier
{
    Task<AddressVerificationResult> VerifyAsync(AddressToVerify address, CancellationToken ct = default);
}

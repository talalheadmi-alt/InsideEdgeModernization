using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;

namespace Acuative.InsideEdge.Application.Setup.Services;

public interface ITermsOfBillingService : IGenericService<TermsOfBilling, TermsOfBillingDto, CreateTermsOfBillingRequest, UpdateTermsOfBillingRequest>
{
}

using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Domain.Setup.Shipping;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Services;

public interface ICountryShippingReqService : IGenericService<CountryShippingReq, CountryShippingReqDto, CreateCountryShippingReqRequest, UpdateCountryShippingReqRequest>
{
}

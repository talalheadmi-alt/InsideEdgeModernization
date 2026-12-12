using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Services;

public sealed class CountryShippingReqService(
    IUnitOfWork unitOfWork,
    IReadRepository<CountryShippingReq> reader,
    IValidator<CreateCountryShippingReqRequest> createValidator,
    IValidator<UpdateCountryShippingReqRequest> updateValidator)
    : GenericService<CountryShippingReq, CountryShippingReqDto, CreateCountryShippingReqRequest, UpdateCountryShippingReqRequest>(unitOfWork, reader, createValidator, updateValidator), ICountryShippingReqService
{
}

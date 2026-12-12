using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Shipping.Contracts;
using Acuative.InsideEdge.Domain.Setup.Shipping;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Shipping.Services;

public sealed class CountryShipMethodService(
    IUnitOfWork unitOfWork,
    IReadRepository<CountryShipMethod> reader,
    IValidator<CreateCountryShipMethodRequest> createValidator,
    IValidator<UpdateCountryShipMethodRequest> updateValidator)
    : GenericService<CountryShipMethod, CountryShipMethodDto, CreateCountryShipMethodRequest, UpdateCountryShipMethodRequest>(unitOfWork, reader, createValidator, updateValidator), ICountryShipMethodService
{
}

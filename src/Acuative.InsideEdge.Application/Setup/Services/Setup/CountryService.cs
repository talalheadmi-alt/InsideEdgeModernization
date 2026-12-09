using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class CountryService(
    IUnitOfWork unitOfWork,
    IReadRepository<Country> reader,
    IValidator<CreateCountryRequest> createValidator,
    IValidator<UpdateCountryRequest> updateValidator)
    : GenericService<Country, CountryDto, CreateCountryRequest, UpdateCountryRequest>(unitOfWork, reader, createValidator, updateValidator), ICountryService
{
}

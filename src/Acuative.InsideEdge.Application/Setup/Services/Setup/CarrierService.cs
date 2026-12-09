using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class CarrierService(
    IUnitOfWork unitOfWork,
    IReadRepository<Carrier> reader,
    IValidator<CreateCarrierRequest> createValidator,
    IValidator<UpdateCarrierRequest> updateValidator)
    : GenericService<Carrier, CarrierDto, CreateCarrierRequest, UpdateCarrierRequest>(unitOfWork, reader, createValidator, updateValidator), ICarrierService
{
}

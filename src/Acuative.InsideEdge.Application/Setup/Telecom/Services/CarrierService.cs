using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using Acuative.InsideEdge.Domain.Setup.Telecom;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Services;

public sealed class CarrierService(
    IUnitOfWork unitOfWork,
    IReadRepository<Carrier> reader,
    IValidator<CreateCarrierRequest> createValidator,
    IValidator<UpdateCarrierRequest> updateValidator)
    : GenericService<Carrier, CarrierDto, CreateCarrierRequest, UpdateCarrierRequest>(unitOfWork, reader, createValidator, updateValidator), ICarrierService
{
}

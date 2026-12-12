using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using Acuative.InsideEdge.Domain.Setup.Telecom;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Services;

public sealed class CarrierPicCdService(
    IUnitOfWork unitOfWork,
    IReadRepository<CarrierPicCd> reader,
    IValidator<CreateCarrierPicCdRequest> createValidator,
    IValidator<UpdateCarrierPicCdRequest> updateValidator)
    : GenericService<CarrierPicCd, CarrierPicCdDto, CreateCarrierPicCdRequest, UpdateCarrierPicCdRequest>(unitOfWork, reader, createValidator, updateValidator), ICarrierPicCdService
{
}

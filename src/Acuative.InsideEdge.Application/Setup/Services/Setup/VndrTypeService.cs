using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class VndrTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<VndrType> reader,
    IValidator<CreateVndrTypeRequest> createValidator,
    IValidator<UpdateVndrTypeRequest> updateValidator)
    : GenericService<VndrType, VndrTypeDto, CreateVndrTypeRequest, UpdateVndrTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IVndrTypeService
{
}

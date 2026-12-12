using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Vendors.Contracts;
using Acuative.InsideEdge.Domain.Setup.Vendors;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Vendors.Services;

public sealed class VndrTypeService(
    IUnitOfWork unitOfWork,
    IReadRepository<VndrType> reader,
    IValidator<CreateVndrTypeRequest> createValidator,
    IValidator<UpdateVndrTypeRequest> updateValidator)
    : GenericService<VndrType, VndrTypeDto, CreateVndrTypeRequest, UpdateVndrTypeRequest>(unitOfWork, reader, createValidator, updateValidator), IVndrTypeService
{
}

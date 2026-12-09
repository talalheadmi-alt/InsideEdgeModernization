using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class OfficeService(
    IUnitOfWork unitOfWork,
    IReadRepository<Office> reader,
    IValidator<CreateOfficeRequest> createValidator,
    IValidator<UpdateOfficeRequest> updateValidator)
    : GenericService<Office, OfficeDto, CreateOfficeRequest, UpdateOfficeRequest>(unitOfWork, reader, createValidator, updateValidator), IOfficeService
{
}

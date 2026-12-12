using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.ReferenceCodes.Contracts;
using Acuative.InsideEdge.Domain.Setup.ReferenceCodes;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.ReferenceCodes.Services;

public sealed class StatusService(
    IUnitOfWork unitOfWork,
    IReadRepository<Status> reader,
    IValidator<CreateStatusRequest> createValidator,
    IValidator<UpdateStatusRequest> updateValidator)
    : GenericService<Status, StatusDto, CreateStatusRequest, UpdateStatusRequest>(unitOfWork, reader, createValidator, updateValidator), IStatusService
{
}

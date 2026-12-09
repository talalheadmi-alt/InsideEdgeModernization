using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Contracts;
using Acuative.InsideEdge.Domain.Setup;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Services.Setup;

public sealed class ConfirmedApptmtService(
    IUnitOfWork unitOfWork,
    IReadRepository<ConfirmedApptmt> reader,
    IValidator<CreateConfirmedApptmtRequest> createValidator,
    IValidator<UpdateConfirmedApptmtRequest> updateValidator)
    : GenericService<ConfirmedApptmt, ConfirmedApptmtDto, CreateConfirmedApptmtRequest, UpdateConfirmedApptmtRequest>(unitOfWork, reader, createValidator, updateValidator), IConfirmedApptmtService
{
}

using Acuative.InsideEdge.Application.Common.Services;
using Acuative.InsideEdge.Application.Interfaces.Persistence;
using Acuative.InsideEdge.Application.Setup.Telecom.Contracts;
using Acuative.InsideEdge.Domain.Setup.Telecom;
using FluentValidation;

namespace Acuative.InsideEdge.Application.Setup.Telecom.Services;

public sealed class LineNumOptionService(
    IUnitOfWork unitOfWork,
    IReadRepository<LineNumOption> reader,
    IValidator<CreateLineNumOptionRequest> createValidator,
    IValidator<UpdateLineNumOptionRequest> updateValidator)
    : GenericService<LineNumOption, LineNumOptionDto, CreateLineNumOptionRequest, UpdateLineNumOptionRequest>(unitOfWork, reader, createValidator, updateValidator), ILineNumOptionService
{
}
